using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniContract.Data;
using MiniContract.Endpoints;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

public class DocumentSignatureFieldsAndWorkerTests
{
    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new List<Claim>
            {
                new("sub", "legal-ops"),
                new("name", "legal-ops"),
                new("email", "legal@vinacore.vn"),
                new("role", "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestScheme", "name", "role");
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "TestScheme")));
        }
    }

    private static async Task<(WebApplication App, HttpClient Client, string ConnStr)> StartHostAsync(string dbFile)
    {
        var connStr = $"Data Source={dbFile}";
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connStr));
        builder.Services.AddScoped<ITenantContext, TenantContext>();
        builder.Services.AddScoped<IContractService, ContractService>();
        builder.Services.AddScoped<IContractExportService, ContractExportService>();
        builder.Services.AddScoped<IContractSignatureFieldsService, ContractSignatureFieldsService>();
        builder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
        builder.Services.AddScoped<IBrevoEmailService, BrevoEmailService>();
        builder.Services.AddSingleton<ISignatureService, SignatureService>();
        builder.Services.AddSingleton<OtpService>();
        builder.Services.AddHttpClient();
        builder.Services.AddAuthentication(opts =>
        {
            opts.DefaultAuthenticateScheme = "TestScheme";
            opts.DefaultChallengeScheme = "TestScheme";
        }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(MiniContract.Controllers.ApiV1EnvelopesFieldsController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.Use(async (ctx, next) =>
        {
            ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
            await next();
        });
        app.MapBulkEnvelopeEndpoints(connStr);
        app.MapControllers();
        await app.StartAsync();

        var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        return (app, client, connStr);
    }

    private static void TryDeleteDb(string dbFile)
    {
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(dbFile)) File.Delete(dbFile); } catch { }
        try { if (File.Exists(dbFile + "-wal")) File.Delete(dbFile + "-wal"); } catch { }
        try { if (File.Exists(dbFile + "-shm")) File.Delete(dbFile + "-shm"); } catch { }
    }

    [Fact]
    public async Task DocumentSignatureFields_SaveNormalizedRatios_And_ApplySignedFields_ProducesValidPdf()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_dsf_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client, _) = await StartHostAsync(dbFile);
            await using (app)
            using (client)
            {
                int contractId;
                using (var scope = app.Services.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    contractId = await db.Contracts.Select(c => c.Id).FirstAsync();
                }

                // 1. PUT normalized DocumentSignatureField coordinates
                var putResp = await client.PutAsJsonAsync($"/api/v1/envelopes/{contractId}/fields", new
                {
                    syncToMiniSign = false,
                    note = "Đặt tọa độ chuẩn hóa 0..1",
                    fields = new object[]
                    {
                        new { fieldKey = "SIG-A-1", fieldType = "Signature", pageNo = 1, xRatio = 0.10, yRatio = 0.72, widthRatio = 0.32, heightRatio = 0.08, signerRole = "PARTY_A", signerName = "Nguyễn Văn An", label = "Chữ ký Bên A", required = true },
                        new { fieldKey = "STAMP-A-1", fieldType = "Stamp", pageNo = 1, xRatio = 0.35, yRatio = 0.70, widthRatio = 0.18, heightRatio = 0.11, signerRole = "PARTY_A", signerName = "VinaCore JSC", label = "Con dấu", required = true },
                        new { fieldKey = "DATE-B-1", fieldType = "Date", pageNo = 1, xRatio = 0.58, yRatio = 0.82, widthRatio = 0.24, heightRatio = 0.045, signerRole = "PARTY_B", signerName = "Đối tác B", label = "Ngày ký", required = true }
                    }
                });
                Assert.Equal(HttpStatusCode.OK, putResp.StatusCode);
                var putJson = await putResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(putJson.GetProperty("ok").GetBoolean());
                Assert.Equal(3, putJson.GetProperty("documentSignatureFields").GetArrayLength());

                // 2. GET fields verifies persistence
                var getResp = await client.GetAsync($"/api/v1/envelopes/{contractId}/fields");
                Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
                var getJson = await getResp.Content.ReadFromJsonAsync<JsonElement>();
                var f0 = getJson.GetProperty("documentSignatureFields").EnumerateArray().First(x => x.GetProperty("fieldKey").GetString() == "SIG-A-1");
                Assert.Equal("Signature", f0.GetProperty("fieldType").GetString());
                Assert.Equal(0.10, f0.GetProperty("xRatio").GetDouble(), 3);

                // 3. POST apply-signed-fields stamps onto real PDF
                var applyResp = await client.PostAsJsonAsync($"/api/v1/envelopes/{contractId}/apply-signed-fields", new
                {
                    signerName = "Nguyễn Văn An",
                    certSerial = "540199AA88BB7701",
                    signingReason = "Ký số hợp đồng chuẩn PAdES"
                });
                Assert.Equal(HttpStatusCode.OK, applyResp.StatusCode);
                var applyJson = await applyResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(applyJson.GetProperty("ok").GetBoolean());
                Assert.Equal(3, applyJson.GetProperty("appliedFieldCount").GetInt32());
                Assert.Equal(64, applyJson.GetProperty("documentSha256").GetString()!.Length);
                var pdfBytes = Convert.FromBase64String(applyJson.GetProperty("pdfBase64").GetString()!);
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

                // 4. GET signed-fields.pdf returns valid binary PDF
                var dlResp = await client.GetAsync($"/api/v1/envelopes/{contractId}/signed-fields.pdf");
                Assert.Equal(HttpStatusCode.OK, dlResp.StatusCode);
                Assert.Equal("application/pdf", dlResp.Content.Headers.ContentType?.MediaType);
                var dlBytes = await dlResp.Content.ReadAsByteArrayAsync();
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(dlBytes, 0, 5));
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public async Task BulkEnvelopeJob_And_EnvelopeExpiryAndReminderWorker_AutoReminds24h_And_AutoExpiresOverdue()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_worker_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client, connStr) = await StartHostAsync(dbFile);
            await using (app)
            using (client)
            {
                // 1. Import via /api/v1/envelopes/bulk-send/import-csv with 24h reminder & 5-day expiry
                var csv = """
FullName,Email,TaxOrCccd,Position,SalaryVnd
Nguyễn Văn An,an.nv@vinacore.vn,001089012345,Trưởng phòng KD,26000000
Trần Thị Bình,binh.tt@vinacore.vn,079194023456,Chuyên viên KD,14500000
""";
                var impResp = await client.PostAsJsonAsync("/api/v1/envelopes/bulk-send/import-csv", new
                {
                    title = "Lô Worker Test 24h",
                    templateCode = "HDLD-WORKER-24",
                    category = "HĐLĐ",
                    reminderIntervalHours = 24,
                    expiresInDays = 5,
                    csvText = csv
                });
                Assert.Equal(HttpStatusCode.OK, impResp.StatusCode);
                var impJson = await impResp.Content.ReadFromJsonAsync<JsonElement>();
                var batchId = impJson.GetProperty("batch").GetProperty("id").GetInt64();
                var jobId = impJson.GetProperty("job").GetProperty("id").GetInt64();
                Assert.Equal(24, impJson.GetProperty("job").GetProperty("reminderIntervalHours").GetInt32());
                Assert.Equal("Queued", impJson.GetProperty("job").GetProperty("status").GetString());

                // Dispatch batch so recipients are Sent
                var dispResp = await client.PostAsJsonAsync($"/api/v1/bulk-envelope/batches/{batchId}/dispatch", new
                {
                    dispatchedBy = "HR Ops",
                    note = "Phát hành test worker"
                });
                Assert.Equal(HttpStatusCode.OK, dispResp.StatusCode);

                // 2. Create an overdue contract to verify EF Core contract expiry too
                using (var scope = app.Services.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    db.Contracts.Add(new Contract
                    {
                        OrgId = TenantContext.DefaultOrgId,
                        Code = "HD-OVERDUE-999",
                        Title = "Hợp đồng Test Quá hạn",
                        Status = ContractStatus.Sent,
                        WorkflowStage = "WaitingPartyB",
                        EffDateStart = DateTime.UtcNow.Date.AddDays(-60),
                        EffDateEnd = DateTime.UtcNow.Date.AddDays(-2)
                    });
                    await db.SaveChangesAsync();
                }

                // 3. Run worker cycle simulated +26h later -> should auto-remind (not expire yet since expiry is +5d)
                var sim26h = DateTime.UtcNow.AddHours(26).ToString("O");
                var cycle1Resp = await client.PostAsJsonAsync("/api/v1/bulk-envelope/jobs/run-worker-cycle", new { simulatedUtcNow = sim26h });
                Assert.Equal(HttpStatusCode.OK, cycle1Resp.StatusCode);
                var cycle1 = await cycle1Resp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(cycle1.GetProperty("ok").GetBoolean());
                Assert.True(cycle1.GetProperty("remindedCount").GetInt32() >= 2);
                Assert.True(cycle1.GetProperty("expiredContractsCount").GetInt32() >= 1);

                // Verify job status became Reminding
                var jobsJson1 = await client.GetFromJsonAsync<JsonElement>("/api/v1/bulk-envelope/jobs");
                var job1 = jobsJson1.GetProperty("items").EnumerateArray().First(j => j.GetProperty("id").GetInt64() == jobId);
                Assert.Equal("Reminding", job1.GetProperty("status").GetString());

                // 4. Update schedule to 72h & expire in past -> next worker cycle auto-expires the batch & job
                var pastExp = DateTime.UtcNow.AddHours(-1).ToString("O");
                var schedResp = await client.PutAsJsonAsync($"/api/v1/bulk-envelope/jobs/{jobId}/schedule", new
                {
                    reminderIntervalHours = 72,
                    expiresAt = pastExp,
                    autoExpireEnabled = true
                });
                Assert.Equal(HttpStatusCode.OK, schedResp.StatusCode);

                var cycle2Resp = await client.PostAsJsonAsync("/api/v1/bulk-envelope/jobs/run-worker-cycle", new { });
                Assert.Equal(HttpStatusCode.OK, cycle2Resp.StatusCode);
                var cycle2 = await cycle2Resp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(cycle2.GetProperty("expiredBatchesCount").GetInt32() >= 1);
                Assert.True(cycle2.GetProperty("expiredRecipientsCount").GetInt32() >= 2);

                var jobsJson2 = await client.GetFromJsonAsync<JsonElement>("/api/v1/bulk-envelope/jobs");
                var job2 = jobsJson2.GetProperty("items").EnumerateArray().First(j => j.GetProperty("id").GetInt64() == jobId);
                Assert.Equal("Expired", job2.GetProperty("status").GetString());
                Assert.Equal(2, job2.GetProperty("failedCount").GetInt32());

                // Verify overdue contract transitioned to Expired
                using (var scope = app.Services.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var expiredContract = await db.Contracts.AsNoTracking().FirstAsync(c => c.Code == "HD-OVERDUE-999");
                    Assert.Equal("Expired", expiredContract.WorkflowStage);
                    Assert.Equal(EffStatus.Finished, expiredContract.EffStatus);
                }
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }
}
