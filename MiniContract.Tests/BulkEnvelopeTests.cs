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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniContract.Endpoints;
using Xunit;

namespace MiniContract.Tests;

public class BulkEnvelopeTests
{
    private sealed class TestHeaderAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var uid = Request.Headers.TryGetValue("X-Test-User", out var u) && !string.IsNullOrWhiteSpace(u)
                ? u.ToString()
                : "hr.admin";
            var claims = new List<Claim>
            {
                new("sub", uid),
                new("name", uid),
                new("email", $"{uid}@vinacore.vn"),
                new("role", "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestScheme", "name", "role");
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "TestScheme")));
        }
    }

    private static async Task<(WebApplication App, HttpClient Client)> StartTestHostAsync(string dbFile)
    {
        var connStr = $"Data Source={dbFile}";
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddAuthentication(opts =>
        {
            opts.DefaultAuthenticateScheme = "TestScheme";
            opts.DefaultChallengeScheme = "TestScheme";
        }).AddScheme<AuthenticationSchemeOptions, TestHeaderAuthHandler>("TestScheme", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<MiniContract.Data.ITenantContext>(_ => new MiniContract.Data.TenantContext { OrgId = MiniContract.Data.TenantContext.DefaultOrgId }); // API lọc theo tổ chức

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapBulkEnvelopeEndpoints(connStr);
        await app.StartAsync();

        var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        client.DefaultRequestHeaders.Add("X-Test-User", "hr.manager");
        return (app, client);
    }

    private static void TryDeleteDb(string dbFile)
    {
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(dbFile)) File.Delete(dbFile); } catch { }
        try { if (File.Exists(dbFile + "-wal")) File.Delete(dbFile + "-wal"); } catch { }
        try { if (File.Exists(dbFile + "-shm")) File.Delete(dbFile + "-shm"); } catch { }
    }

    [Fact]
    public async Task Summary_And_Batches_SeedAtLeast4Batches_And14Recipients_WithFilters()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_bulk_seed_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client) = await StartTestHostAsync(dbFile);
            await using (app)
            using (client)
            {
                var sumResp = await client.GetAsync("/api/v1/bulk-envelope/summary");
                Assert.Equal(HttpStatusCode.OK, sumResp.StatusCode);
                var sum = await sumResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(sum.GetProperty("totalBatches").GetInt32() >= 4);
                Assert.True(sum.GetProperty("totalRecipients").GetInt32() >= 14);
                Assert.True(sum.GetProperty("draftCount").GetInt32() >= 1);
                Assert.True(sum.GetProperty("sentCount").GetInt32() >= 1);
                Assert.True(sum.GetProperty("openedCount").GetInt32() >= 1);
                Assert.True(sum.GetProperty("signedCount").GetInt32() >= 1);
                Assert.True(sum.GetProperty("remindedCount").GetInt32() >= 1);

                var batchesResp = await client.GetAsync("/api/v1/bulk-envelope/batches");
                Assert.Equal(HttpStatusCode.OK, batchesResp.StatusCode);
                var data = await batchesResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(data.GetProperty("batches").GetArrayLength() >= 4);
                Assert.True(data.GetProperty("recipients").GetArrayLength() >= 14);

                var searchResp = await client.GetAsync("/api/v1/bulk-envelope/batches?q=NDA");
                Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
                var searchJson = await searchResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(1, searchJson.GetProperty("total").GetInt32());
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public async Task ImportCsv_DeduplicatesByEmailAndCccd_And_Dispatch_TransitionsDraftsToSent()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_bulk_csv_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client) = await StartTestHostAsync(dbFile);
            await using (app)
            using (client)
            {
                var csv = """
FullName,Email,TaxOrCccd,Position,SalaryVnd
Nguyễn Văn An,an.nv@vinacore.vn,001093001122,Kỹ sư Hệ thống,36000000
Trần Thị Bình,binh.tt@vinacore.vn,001195002233,Chuyên viên Kinh doanh,28500000
Trùng Email,an.nv@vinacore.vn,001099999999,Kỹ sư,36000000
Trùng CCCD,khac@vinacore.vn,001195002233,Chuyên viên,28500000
Dòng Lỗi Thiếu Email,not-an-email,001094001111,Staff,15000000
Lê Hoàng Cường,cuong.lh@vinacore.vn,079092003344,Trưởng phòng Dự án,48000000
""";

                var importResp = await client.PostAsJsonAsync("/api/v1/bulk-envelope/batches/import-csv", new
                {
                    title = "Lô Test Mail-Merge Q2/2026",
                    templateCode = "HDLD-2026-Q2",
                    category = "HĐLĐ",
                    csvText = csv
                });
                Assert.Equal(HttpStatusCode.OK, importResp.StatusCode);
                var imp = await importResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(3, imp.GetProperty("importedCount").GetInt32());
                Assert.Equal(2, imp.GetProperty("duplicateSkippedCount").GetInt32());
                Assert.Equal(1, imp.GetProperty("invalidSkippedCount").GetInt32());

                var batch = imp.GetProperty("batch");
                var batchId = batch.GetProperty("id").GetInt64();
                Assert.Equal("Draft", batch.GetProperty("status").GetString());
                Assert.Equal(3, batch.GetProperty("draftCount").GetInt32());

                // Dispatch all Draft recipients -> Sent + audit diff
                var dispResp = await client.PostAsJsonAsync($"/api/v1/bulk-envelope/batches/{batchId}/dispatch", new
                {
                    dispatchedBy = "HR Manager",
                    note = "Phát hành đợt 2"
                });
                Assert.Equal(HttpStatusCode.OK, dispResp.StatusCode);
                var disp = await dispResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(3, disp.GetProperty("dispatchedCount").GetInt32());
                Assert.Equal("Dispatched", disp.GetProperty("batch").GetProperty("status").GetString());
                Assert.Equal(3, disp.GetProperty("batch").GetProperty("sentCount").GetInt32());
                Assert.Equal(0, disp.GetProperty("batch").GetProperty("draftCount").GetInt32());
                Assert.Equal("Draft", disp.GetProperty("auditEntry").GetProperty("before").GetProperty("batchStatus").GetString());
                Assert.Equal("Dispatched", disp.GetProperty("auditEntry").GetProperty("after").GetProperty("batchStatus").GetString());
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public async Task BatchRemind_RemindsUnsignedRecipients_SkipsSigned_AndLogsAuditDiff()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_bulk_remind_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client) = await StartTestHostAsync(dbFile);
            await using (app)
            using (client)
            {
                var data = await client.GetFromJsonAsync<JsonElement>("/api/v1/bulk-envelope/batches");
                var recs = data.GetProperty("recipients").EnumerateArray().ToList();

                var signedRec = recs.First(r => r.GetProperty("status").GetString() == "Signed");
                var unsignedRecs = recs.Where(r => r.GetProperty("status").GetString() is "Sent" or "Opened").Take(2).ToList();
                Assert.Equal(2, unsignedRecs.Count);

                var targetIds = new List<long> { signedRec.GetProperty("id").GetInt64() };
                targetIds.AddRange(unsignedRecs.Select(r => r.GetProperty("id").GetInt64()));

                var remResp = await client.PostAsJsonAsync("/api/v1/bulk-envelope/batches/recipients/batch-remind", new
                {
                    recipientIds = targetIds,
                    remindedBy = "Pháp chế",
                    channel = "Email + Zalo ZNS",
                    message = "Nhắc ký trước 17h"
                });
                Assert.Equal(HttpStatusCode.OK, remResp.StatusCode);
                var rem = await remResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(3, rem.GetProperty("requested").GetInt32());
                Assert.Equal(2, rem.GetProperty("remindedCount").GetInt32());
                Assert.Equal(1, rem.GetProperty("skippedSignedCount").GetInt32());
                Assert.Equal(2, rem.GetProperty("auditEntries").GetArrayLength());

                foreach (var entry in rem.GetProperty("auditEntries").EnumerateArray())
                {
                    Assert.Equal("Reminded", entry.GetProperty("after").GetProperty("status").GetString());
                    Assert.True(entry.GetProperty("after").GetProperty("remindCount").GetInt32() >= 1);
                }
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public void PureReactSpa_BulkEnvelopePage_HasZeroIframeAndZeroLegacyBrand()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var pagePath = Path.Combine(root, "clientapp", "src", "pages", "BulkEnvelopePage.jsx");
        Assert.True(File.Exists(pagePath), "BulkEnvelopePage.jsx must exist.");
        var text = File.ReadAllText(pagePath, Encoding.UTF8);
        Assert.DoesNotContain("<iframe", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("idocNet", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("eCore", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("VinaKpiStrip", text);
        Assert.Contains("VinaListToolbar", text);
        Assert.Contains("VinaSavedViewsBar", text);
        Assert.Contains("VinaFloatingBulkBar", text);
        Assert.Contains("VinaAuditDiffDrawer", text);
    }
}
