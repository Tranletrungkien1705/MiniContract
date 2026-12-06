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

/// <summary>
/// Kiểm thử tích hợp cho 14 màn hình đóng 100% nguồn 2020.6.QContract,
/// dữ liệu mẫu doanh nghiệp phong phú và phân tích điều hành.
/// </summary>
public class EnterpriseClosureTests
{
    private static async Task<(
        AppDbContext db,
        EnterpriseClosureService closureSvc,
        ContractService cSvc,
        TempContractService tplSvc,
        SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (
            db,
            new EnterpriseClosureService(db, tenant),
            new ContractService(db, new SignatureService(), new OtpService()),
            new TempContractService(db),
            conn);
    }

    [Fact]
    public async Task RichEnterpriseSeedData_MeetsExpectedCounts_And_IsIdempotent()
    {
        var (db, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Gọi SeedAsync lần 2 để kiểm tra idempotent hoàn toàn
            await Seeder.SeedAsync(db);

            Assert.True(await db.ContractTypes.CountAsync() >= 8);
            Assert.True(await db.TempContracts.CountAsync() >= 10);
            Assert.True(await db.Customers.CountAsync() >= 12);
            Assert.True(await db.Contracts.CountAsync() >= 12);
            Assert.True(await db.ContractCheckers.CountAsync() >= 5);
            Assert.True(await db.ContractElements.CountAsync() >= 10);
            Assert.True(await db.ContractSendHists.CountAsync() >= 5);
            Assert.True(await db.ContractDocumentAssets.CountAsync() >= 6);
            Assert.True(await db.ESignProcessingJobs.CountAsync() >= 3);
            Assert.True(await db.ESignDiagnosticLogs.CountAsync() >= 3);
        }
    }

    [Fact]
    public async Task DocumentVault_ProcessingJobs_Diagnostics_And_Analytics_Work_And_IsolateTenants()
    {
        var (db, closureSvc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Document Vault CRUD + LIKE search
            var created = await closureSvc.UpsertDocumentAsync(null, new DocumentAssetInput
            {
                FolderPath = "/HopDong",
                FileName = "HD-ENTERPRISE-TEST.pdf",
                FileUrl = "/Contract/Pdf/99",
                RefContractCode = "HD2605-0005",
                RefType = "CONTRACT",
                Description = "Tài liệu kiểm thử Enterprise",
                SizeBytes = 320_000
            });
            Assert.True(created.ok, created.msg);

            var search = await closureSvc.SearchDocumentsAsync(new DocumentAssetFilter { Keyword = "enterprise", FolderPath = "/HopDong" });
            Assert.Contains(search.Items, x => x.Id == created.data!.Id);

            // 2. ESign Processing Job (FrmProsessing)
            var job = await closureSvc.UpsertProcessingJobAsync(null, new ESignProcessingJobInput
            {
                ContractCode = "HD2605-0005",
                FileName = "HD2605-0005_FPTIS.pdf",
                SignType = "USBTOKEN",
                ProgressPercent = 45,
                PercentageLabel = "45% — Đang băm SHA-256"
            });
            Assert.True(job.ok, job.msg);
            Assert.Equal("Running", job.data!.Status);

            var updatedJob = await closureSvc.UpsertProcessingJobAsync(job.data.Id, new ESignProcessingJobInput
            {
                ContractCode = "HD2605-0005",
                ProgressPercent = 100
            });
            Assert.True(updatedJob.ok);
            Assert.Equal("Completed", updatedJob.data!.Status);

            // 3. ESign Diagnostic (SignTest)
            var diag = await closureSvc.RunDiagnosticTestAsync(new ESignDiagnosticInput
            {
                TestMode = "REMOTE_CA",
                ContractCode = "HD2605-0006",
                Actor = "test"
            });
            Assert.True(diag.ok);
            Assert.Equal("VNPT-SMARTCA", diag.data.IssuerCN);

            // 4. Executive Analytics & System Health
            var analytics = await closureSvc.GetExecutiveAnalyticsAsync();
            Assert.NotEmpty(analytics.ByType);
            Assert.Equal(6, analytics.ByMonth.Count);
            Assert.Equal(5, analytics.ByStatus.Count);
            Assert.NotEmpty(analytics.PendingInbox);

            var health = await closureSvc.GetSystemHealthSnapshotAsync();
            Assert.Equal("OK", health.Status);
            Assert.True(health.ContractsCount >= 12);

            // 5. Multi-tenant isolation
            var org2 = Guid.NewGuid();
            db.Orgs.Add(new Org { Id = org2, Name = "Tenant B", ApiKey = "ctr_b" });
            await db.SaveChangesAsync();

            var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var db2 = new AppDbContext(opt, new TenantContext { OrgId = org2 });
            var svc2 = new EnterpriseClosureService(db2, new TenantContext { OrgId = org2 });
            var docs2 = await svc2.SearchDocumentsAsync(new DocumentAssetFilter());
            Assert.Empty(docs2.Items);
        }
    }

    [Fact]
    public async Task All14RemainingQContractScreens_HttpGet_Return200_WithProvenanceAndCleanDom()
    {
        var (db, closureSvc, cSvc, tplSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(EnterpriseClosureController).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddScoped(_ => db);
            builder.Services.AddScoped<IEnterpriseClosureService>(_ => closureSvc);
            builder.Services.AddScoped<IContractService>(_ => cSvc);
            builder.Services.AddScoped<ITempContractService>(_ => tplSvc);
            builder.Services.AddControllersWithViews().AddApplicationPart(typeof(EnterpriseClosureController).Assembly);

            await using var app = builder.Build();
            app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
            await app.StartAsync();

            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            var routes = new (string Url, string Provenance)[]
            {
                ("/CKFinder/Connector", "port 1:1 ckfinder/core/connector/aspx/connector.aspx — ContractDocumentAsset"),
                ("/CKFinder/Popup", "port 1:1 ckfinder/_samples/aspx/popup.aspx — ContractDocumentAsset"),
                ("/CKFinder/Popups", "port 1:1 ckfinder/_samples/aspx/popups.aspx — ContractDocumentAsset"),
                ("/CKFinder/Standalone", "port 1:1 ckfinder/_samples/aspx/standalone.aspx — ContractDocumentAsset"),
                ("/Contract_Contract/Modal_20221102", "port 1:1 Contract_Contract/Modal_20221102.cshtml — Contract_Contract"),
                ("/Home/s", "port 1:1 Igoss/Views/Home/s.cshtml — SystemHealth"),
                ("/Contract_TempContract/Scripts_20220111", "port 1:1 Contract_TempContract/Scripts_20220111.cshtml — Contract_TempContract"),
                ("/Contract_Contract/Scripts_20221102", "port 1:1 Contract_Contract/Scripts_20221102.cshtml — Contract_ContractParty"),
                ("/Contract_Contract/SignCopy", "port 1:1 Contract_Contract/Sign - Copy.cshtml — Contract_Contract"),
                ("/Contract_Contract/SignScripts_bk", "port 1:1 Contract_Contract/SignScripts_bk.cshtml — Contract_ContractElement"),
                ("/Contract_Contract/SignTest", "port 1:1 Contract_Contract/SignTest.cshtml — ESignDiagnosticLog"),
                ("/Contract_Contract/Template_20221102", "port 1:1 Contract_Contract/Template_20221102.cshtml — Contract_ContractParty"),
                ("/Contract_TempContract/UpdateCopy", "port 1:1 Contract_TempContract/Update - Copy.cshtml — Contract_TempContract"),
                ("/ESign/Processing", "port 1:1 idn.ESign.Application/FrmProsessing.cs — ESignProcessingJob"),
            };

            foreach (var (url, prov) in routes)
            {
                var resp = await client.GetAsync(url);
                var html = await resp.Content.ReadAsStringAsync();
                Assert.True(resp.IsSuccessStatusCode, $"{url} returned {(int)resp.StatusCode}: {html[..Math.Min(500, html.Length)]}");
                Assert.Contains(prov, html);
                Assert.DoesNotContain("onclick=", html, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(".innerHTML", html, StringComparison.OrdinalIgnoreCase);
            }

            await app.StopAsync();
        }
    }
}
