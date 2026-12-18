using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniContract.Controllers;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

public class SubscriptionsTests
{
    private static async Task<(AppDbContext db, SubscriptionBillingService svc, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (db, new SubscriptionBillingService(db), conn);
    }

    [Fact]
    public async Task SeedAsync_SeedsSubscriptionsAndRuns_AndIsIdempotent()
    {
        var (db, _, conn) = await NewEnvAsync();
        using (conn)
        {
            await Seeder.EnsureSubscriptionTablesAsync(db);
            await Seeder.SeedAsync(db);

            var schedules = await db.ContractSubscriptionSchedules.ToListAsync();
            var runs = await db.SubscriptionInvoiceRuns.ToListAsync();

            Assert.Equal(4, schedules.Count);
            Assert.Equal(4, runs.Count);
            Assert.Contains(schedules, x => x.SubscriptionCode == "SUB-2026-001" && x.BillingCycle == "Monthly" && x.Status == "Active");
            Assert.Contains(schedules, x => x.SubscriptionCode == "SUB-2026-002" && x.BillingCycle == "Quarterly" && x.Status == "Active");
            Assert.Contains(schedules, x => x.SubscriptionCode == "SUB-2026-003" && x.BillingCycle == "Yearly" && x.Status == "Active");
            Assert.Contains(schedules, x => x.SubscriptionCode == "SUB-2026-004" && x.Status == "Paused");
        }
    }

    [Fact]
    public async Task CreateAsync_ValidatesAmountAndUniqueCode()
    {
        var (db, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var zeroAmount = await svc.CreateAsync(new CreateSubscriptionRequest(
                SubscriptionCode: "SUB-TEST-ZERO",
                ContractCode: "HD-001",
                CustomerCode: "KH-001",
                CustomerName: "Công ty Test",
                PlanName: "Gói Test",
                BillingCycle: "Monthly",
                AmountVnd: 0m));
            Assert.False(zeroAmount.Ok);

            var negAmount = await svc.CreateAsync(new CreateSubscriptionRequest(
                SubscriptionCode: "SUB-TEST-NEG",
                ContractCode: "HD-001",
                CustomerCode: "KH-001",
                CustomerName: "Công ty Test",
                PlanName: "Gói Test",
                BillingCycle: "Monthly",
                AmountVnd: -500_000m));
            Assert.False(negAmount.Ok);

            var badCycle = await svc.CreateAsync(new CreateSubscriptionRequest(
                SubscriptionCode: "SUB-TEST-CYCLE",
                ContractCode: "HD-001",
                CustomerCode: "KH-001",
                CustomerName: "Công ty Test",
                PlanName: "Gói Test",
                BillingCycle: "Weekly",
                AmountVnd: 1_000_000m));
            Assert.False(badCycle.Ok);

            var duplicateSeed = await svc.CreateAsync(new CreateSubscriptionRequest(
                SubscriptionCode: "sub-2026-001",
                ContractCode: "HD-001",
                CustomerCode: "KH-001",
                CustomerName: "Công ty Test",
                PlanName: "Gói Test",
                BillingCycle: "Monthly",
                AmountVnd: 1_000_000m));
            Assert.False(duplicateSeed.Ok);

            var okRes = await svc.CreateAsync(new CreateSubscriptionRequest(
                SubscriptionCode: "SUB-2026-099",
                ContractCode: "HD-099",
                CustomerCode: "KH-099",
                CustomerName: "Công ty TNHH An Phát",
                PlanName: "Gói eSign Pro",
                BillingCycle: "Quarterly",
                AmountVnd: 15_000_000m,
                VatRatePct: 8m,
                NextRunDateUtc: new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc),
                AutoIssueTt78: true));
            Assert.True(okRes.Ok, okRes.Message);
            Assert.NotNull(okRes.Data);
            Assert.Equal("Active", okRes.Data!.Status);

            var list = await svc.ListAsync(q: "SUB-2026-099");
            Assert.Single(list.Items);
            Assert.Equal(5, list.Summary.TotalSchedules);
        }
    }

    [Fact]
    public async Task RunDueCyclesAsync_CreatesIdempotentPeriodInvoices_AdvancesDates_AndSkipsPaused()
    {
        var (db, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            // Clear seeded schedules for deterministic date assertions
            db.SubscriptionInvoiceRuns.RemoveRange(db.SubscriptionInvoiceRuns);
            db.ContractSubscriptionSchedules.RemoveRange(db.ContractSubscriptionSchedules);
            await db.SaveChangesAsync();

            var runAt = new DateTime(2026, 12, 18, 8, 0, 0, DateTimeKind.Utc);
            var dueDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

            var monthly = (await svc.CreateAsync(new CreateSubscriptionRequest(
                "SUB-M-01", "HD-M-01", "KH-M", "Khách Tháng", "Gói Tháng", "Monthly", 10_000_000m, 10m, dueDate, true))).Data!;
            var quarterly = (await svc.CreateAsync(new CreateSubscriptionRequest(
                "SUB-Q-01", "HD-Q-01", "KH-Q", "Khách Quý", "Gói Quý", "Quarterly", 30_000_000m, 8m, dueDate, true))).Data!;
            var yearly = (await svc.CreateAsync(new CreateSubscriptionRequest(
                "SUB-Y-01", "HD-Y-01", "KH-Y", "Khách Năm", "Gói Năm", "Yearly", 100_000_000m, 10m, dueDate, true))).Data!;
            var paused = (await svc.CreateAsync(new CreateSubscriptionRequest(
                "SUB-P-01", "HD-P-01", "KH-P", "Khách Tạm Ngưng", "Gói Tạm Ngưng", "Monthly", 5_000_000m, 10m, dueDate, true))).Data!;

            var pauseRes = await svc.UpdateStatusAsync(paused.Id, "Paused");
            Assert.True(pauseRes.Ok);

            // First run
            var first = await svc.RunDueCyclesAsync(runAt);
            Assert.Equal(3, first.DueFoundCount);
            Assert.Equal(3, first.IssuedCount);
            Assert.Equal(0, first.SkippedDuplicateCount);

            var mReload = await db.ContractSubscriptionSchedules.AsNoTracking().FirstAsync(x => x.Id == monthly.Id);
            var qReload = await db.ContractSubscriptionSchedules.AsNoTracking().FirstAsync(x => x.Id == quarterly.Id);
            var yReload = await db.ContractSubscriptionSchedules.AsNoTracking().FirstAsync(x => x.Id == yearly.Id);
            var pReload = await db.ContractSubscriptionSchedules.AsNoTracking().FirstAsync(x => x.Id == paused.Id);

            Assert.Equal("2026-12", mReload.LastInvoicedPeriod);
            Assert.Equal(1, mReload.IssuedCount);
            Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc), mReload.NextRunDateUtc);

            Assert.Equal("2026-Q4", qReload.LastInvoicedPeriod);
            Assert.Equal(1, qReload.IssuedCount);
            Assert.Equal(new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc), qReload.NextRunDateUtc);

            Assert.Equal("2026", yReload.LastInvoicedPeriod);
            Assert.Equal(1, yReload.IssuedCount);
            Assert.Equal(new DateTime(2027, 12, 1, 0, 0, 0, DateTimeKind.Utc), yReload.NextRunDateUtc);

            Assert.Equal(0, pReload.IssuedCount);
            Assert.Null(pReload.LastInvoicedPeriod);

            var mRun = await db.SubscriptionInvoiceRuns.AsNoTracking().FirstAsync(r => r.SubscriptionId == monthly.Id);
            Assert.Equal(10_000_000m, mRun.NetAmountVnd);
            Assert.Equal(1_000_000m, mRun.VatAmountVnd);
            Assert.Equal(11_000_000m, mRun.TotalAmountVnd);

            // Immediate re-run produces 0 duplicates
            var second = await svc.RunDueCyclesAsync(runAt);
            Assert.Equal(0, second.DueFoundCount);
            Assert.Equal(0, second.IssuedCount);
            Assert.Equal(3, await db.SubscriptionInvoiceRuns.CountAsync());

            // Even if NextRunDateUtc is pushed back into the same period 2026-12, idempotency prevents duplicate invoice
            var trackedMonthly = await db.ContractSubscriptionSchedules.FirstAsync(x => x.Id == monthly.Id);
            trackedMonthly.NextRunDateUtc = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
            await db.SaveChangesAsync();

            var third = await svc.RunDueCyclesAsync(runAt);
            Assert.Equal(1, third.DueFoundCount);
            Assert.Equal(0, third.IssuedCount);
            Assert.Equal(1, third.SkippedDuplicateCount);
            Assert.Equal(3, await db.SubscriptionInvoiceRuns.CountAsync());
        }
    }

    [Fact]
    public async Task SubscriptionsController_RequiresAuth_AndSupportsCrudAndRunDue()
    {
        var (db, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(SubscriptionsController).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddSingleton(db);
            builder.Services.AddScoped<ISubscriptionBillingService>(_ => svc);
            builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(SubscriptionsController).Assembly);

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            using var anonClient = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
            var anonRes = await anonClient.GetAsync("/api/v1/subscriptions");
            Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);

            var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) };
            var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
            loginRes.EnsureSuccessStatusCode();

            var listRes = await client.GetAsync("/api/v1/subscriptions?status=Active&page=1&pageSize=15");
            listRes.EnsureSuccessStatusCode();
            var listJson = await listRes.Content.ReadFromJsonAsync<SubscriptionListResponse>();
            Assert.NotNull(listJson);
            Assert.Equal(3, listJson!.TotalCount);

            var createRes = await client.PostAsJsonAsync("/api/v1/subscriptions", new CreateSubscriptionRequest(
                SubscriptionCode: "SUB-HTTP-01",
                ContractCode: "HD-HTTP-01",
                CustomerCode: "KH-HTTP",
                CustomerName: "Công ty HTTP Test",
                PlanName: "Gói HTTP",
                BillingCycle: "Monthly",
                AmountVnd: 8_000_000m,
                VatRatePct: 10m,
                NextRunDateUtc: DateTime.UtcNow.AddDays(-1),
                AutoIssueTt78: true));
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

            var runRes = await client.PostAsJsonAsync("/api/v1/subscriptions/run-due", new { });
            runRes.EnsureSuccessStatusCode();

            var runsRes = await client.GetAsync("/api/v1/subscriptions/runs?page=1&pageSize=20");
            runsRes.EnsureSuccessStatusCode();
            var runsJson = await runsRes.Content.ReadFromJsonAsync<SubscriptionRunsResponse>();
            Assert.NotNull(runsJson);
            Assert.Contains(runsJson!.Items, r => r.SubscriptionCode == "SUB-HTTP-01");
        }
    }
}
