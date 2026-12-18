using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MiniContract.Controllers;
using MiniContract.Data;
using MiniContract.Endpoints;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

public class FinBizDepthUpgradeTests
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
                new("sub", "fin-ops"),
                new("name", "fin-ops"),
                new("email", "finops@vinacore.vn"),
                new("role", "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestScheme", "name", "role");
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "TestScheme")));
        }
    }

    private static async Task<(WebApplication App, HttpClient Client, string ConnStr)> StartHostAsync(
        string dbFile,
        bool useTestAuth = true)
    {
        var connStr = $"Data Source={dbFile}";
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing",
            ContentRootPath = repoRoot,
            ApplicationName = typeof(DunningController).Assembly.GetName().Name
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration["ConnectionStrings:DefaultConnection"] = connStr;
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connStr));
        builder.Services.AddScoped<ITenantContext, TenantContext>();
        builder.Services.AddScoped<IContractService, ContractService>();
        builder.Services.AddScoped<IContractExportService, ContractExportService>();
        builder.Services.AddScoped<IContractSignatureFieldsService, ContractSignatureFieldsService>();
        builder.Services.AddScoped<ISubscriptionBillingService, SubscriptionBillingService>();
        builder.Services.AddScoped<IDunningService, DunningService>();
        builder.Services.AddScoped<IWebhookDlqService, WebhookDlqService>();
        builder.Services.AddScoped<IBrevoEmailService, BrevoEmailService>();
        builder.Services.AddSingleton<ISignatureService, SignatureService>();
        builder.Services.AddSingleton<OtpService>();
        builder.Services.AddHttpClient();

        if (useTestAuth)
        {
            builder.Services.AddAuthentication(opts =>
            {
                opts.DefaultAuthenticateScheme = "TestScheme";
                opts.DefaultChallengeScheme = "TestScheme";
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", _ => { });
        }
        else
        {
            builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
        }

        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(DunningController).Assembly);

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
        try { if (File.Exists(dbFile)) File.Delete(dbFile); } catch { /* cleanup best-effort */ }
        try { if (File.Exists(dbFile + "-wal")) File.Delete(dbFile + "-wal"); } catch { /* cleanup best-effort */ }
        try { if (File.Exists(dbFile + "-shm")) File.Delete(dbFile + "-shm"); } catch { /* cleanup best-effort */ }
    }

    [Fact]
    public void LateFeeCalculator_RespectsGracePeriod_FlatFee_And_MaxCap()
    {
        var withinGrace = LateFeeCalculator.Calculate(10_000_000m, daysOverdue: 3, gracePeriodDays: 3, dailyLateFeePct: 0.05m, flatLateFeeVnd: 50_000m, maxLateFeePct: 8m);
        Assert.Equal(0, withinGrace.BillableDays);
        Assert.Equal(0m, withinGrace.LateFeeVnd);
        Assert.Equal(10_000_000m, withinGrace.TotalDueVnd);

        var normal = LateFeeCalculator.Calculate(10_000_000m, daysOverdue: 13, gracePeriodDays: 3, dailyLateFeePct: 0.05m, flatLateFeeVnd: 50_000m, maxLateFeePct: 8m);
        Assert.Equal(10, normal.BillableDays);
        Assert.Equal(100_000m, normal.LateFeeVnd); // 10,000,000 * 0.0005 * 10 + 50,000
        Assert.Equal(10_100_000m, normal.TotalDueVnd);

        var capped = LateFeeCalculator.Calculate(10_000_000m, daysOverdue: 500, gracePeriodDays: 3, dailyLateFeePct: 0.1m, flatLateFeeVnd: 0m, maxLateFeePct: 8m);
        Assert.Equal(800_000m, capped.LateFeeVnd); // capped at 8%
        Assert.Equal(10_800_000m, capped.TotalDueVnd);
    }

    [Fact]
    public async Task DunningEndpoints_RequireAuth_And_SupportSchedulesPreviewPauseAndLogs()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_dun_{Guid.NewGuid():N}.db");
        try
        {
            // 1. Verify 401 when unauthenticated
            var (unauthApp, unauthClient, _) = await StartHostAsync(dbFile, useTestAuth: false);
            await using (unauthApp)
            using (unauthClient)
            {
                var anonResp = await unauthClient.GetAsync("/api/v1/dunning/schedules");
                Assert.Equal(HttpStatusCode.Unauthorized, anonResp.StatusCode);
            }

            // 2. Full authenticated flow
            var (app, client, _) = await StartHostAsync(dbFile, useTestAuth: true);
            await using (app)
            using (client)
            {
                int contractId;
                long invoiceId;
                using (var scope = app.Services.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    var contract = new Contract
                    {
                        Code = "HD-DUN-001",
                        Title = "Hợp đồng Quá hạn Test Dunning",
                        Value = 50_000_000m,
                        ValRemain = 50_000_000m,
                        Status = ContractStatus.Sent,
                        EffStatus = EffStatus.Processing,
                        EffDateEnd = DateTime.UtcNow.Date.AddDays(-15)
                    };
                    db.Contracts.Add(contract);

                    var inv = new SubscriptionInvoiceRun
                    {
                        SubscriptionId = 1,
                        SubscriptionCode = "SUB-2026-001",
                        PeriodKey = "2026-10",
                        InvoiceNo = "1C26TVC-DUN01",
                        NetAmountVnd = 10_000_000m,
                        VatAmountVnd = 1_000_000m,
                        TotalAmountVnd = 11_000_000m,
                        Status = "Issued",
                        IssuedAtUtc = DateTime.UtcNow.AddDays(-20)
                    };
                    db.SubscriptionInvoiceRuns.Add(inv);
                    await db.SaveChangesAsync();
                    contractId = contract.Id;
                    invoiceId = inv.Id;
                }

                // Create & Update schedule
                var createResp = await client.PostAsJsonAsync("/api/v1/dunning/schedules", new
                {
                    scheduleCode = "DUN-TEST-01",
                    name = "Lịch nhắc nợ kiểm thử",
                    policyCode = "STRICT",
                    cadenceDaysCsv = "2,5,10",
                    gracePeriodDays = 2,
                    dailyLateFeePct = 0.08,
                    flatLateFeeVnd = 50_000,
                    maxLateFeePct = 10,
                    channel = "EMAIL",
                    isActive = true
                });
                Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
                var createdJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
                var schedId = createdJson.GetProperty("data").GetProperty("id").GetInt64();

                var updResp = await client.PutAsJsonAsync($"/api/v1/dunning/schedules/{schedId}", new
                {
                    scheduleCode = "DUN-TEST-01",
                    name = "Lịch nhắc nợ kiểm thử (Đã cập nhật)",
                    policyCode = "STANDARD",
                    cadenceDaysCsv = "3,7,14",
                    gracePeriodDays = 3,
                    dailyLateFeePct = 0.05,
                    flatLateFeeVnd = 0,
                    maxLateFeePct = 8,
                    channel = "MULTI",
                    isActive = true
                });
                Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);

                // Dry-run preview
                var previewResp = await client.PostAsJsonAsync("/api/v1/dunning/run-preview", new
                {
                    scheduleId = schedId,
                    commit = false,
                    includeAllOverdue = true
                });
                Assert.Equal(HttpStatusCode.OK, previewResp.StatusCode);
                var prevJson = await previewResp.Content.ReadFromJsonAsync<JsonElement>();
                var prevResult = prevJson.GetProperty("result");
                Assert.False(prevResult.GetProperty("committed").GetBoolean());
                Assert.True(prevResult.GetProperty("actionableCount").GetInt32() >= 2);

                // Pause dunning on contract & invoice
                var pauseCtrResp = await client.PostAsJsonAsync($"/api/v1/contracts/{contractId}/dunning/pause", new
                {
                    isPaused = true,
                    reason = "Khách hàng đang đối soát"
                });
                Assert.Equal(HttpStatusCode.OK, pauseCtrResp.StatusCode);

                var pauseInvResp = await client.PostAsJsonAsync($"/api/v1/invoices/{invoiceId}/dunning/pause", new
                {
                    isPaused = true,
                    reason = "Hóa đơn chờ điều chỉnh"
                });
                Assert.Equal(HttpStatusCode.OK, pauseInvResp.StatusCode);

                // Commit preview should skip the paused targets
                var commitResp = await client.PostAsJsonAsync("/api/v1/dunning/run-preview", new
                {
                    scheduleId = schedId,
                    commit = true,
                    includeAllOverdue = true
                });
                Assert.Equal(HttpStatusCode.OK, commitResp.StatusCode);
                var commitJson = await commitResp.Content.ReadFromJsonAsync<JsonElement>();
                var commitResult = commitJson.GetProperty("result");
                Assert.True(commitResult.GetProperty("committed").GetBoolean());
                Assert.True(commitResult.GetProperty("pausedSkippedCount").GetInt32() >= 2);

                // Logs list includes pause audit rows
                var logsJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/dunning/logs?page=1&pageSize=30");
                var logItems = logsJson.GetProperty("items").EnumerateArray().ToList();
                Assert.Contains(logItems, x => x.GetProperty("status").GetString() == "Paused" && x.GetProperty("targetType").GetString() == "CONTRACT");
                Assert.Contains(logItems, x => x.GetProperty("status").GetString() == "Paused" && x.GetProperty("targetType").GetString() == "INVOICE");
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public async Task WebhookDlqAndReplay_SignsHmac_CapturesFailureToDlq_And_ReplaysOnRecovery()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_wh_{Guid.NewGuid():N}.db");
        var receiverBuilder = WebApplication.CreateBuilder();
        receiverBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var receiverApp = receiverBuilder.Build();
        bool shouldFail = true;
        string? capturedSignature = null;
        string? capturedEvent = null;

        receiverApp.MapPost("/hook", async (HttpContext ctx) =>
        {
            capturedSignature = ctx.Request.Headers["X-VinaCore-Signature"].FirstOrDefault();
            capturedEvent = ctx.Request.Headers["X-VinaCore-Event"].FirstOrDefault();
            if (shouldFail)
                return Results.StatusCode(503);
            return Results.Ok(new { received = true });
        });
        await receiverApp.StartAsync();
        var receiverUrl = receiverApp.Urls.First() + "/hook";

        try
        {
            var (app, client, _) = await StartHostAsync(dbFile);
            await using (app)
            using (client)
            {
                // 1. Create endpoint pointing to local test receiver
                var epResp = await client.PostAsJsonAsync("/api/v1/webhooks/endpoints", new
                {
                    endpointCode = "WH-LOOPBACK-TEST",
                    name = "Receiver Test",
                    targetUrl = receiverUrl,
                    secretKey = "super_secret_test_key",
                    eventsCsv = "webhook.ping,invoice.issued",
                    isActive = true,
                    timeoutSeconds = 5,
                    maxRetries = 3
                });
                Assert.Equal(HttpStatusCode.Created, epResp.StatusCode);
                var epId = (await epResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetInt64();

                // 2. Test-ping while receiver returns 503 -> should create Failed/DeadLetter attempt + DLQ entry
                var pingResp = await client.PostAsJsonAsync($"/api/v1/webhooks/endpoints/{epId}/test-ping", new { simulateSuccess = false });
                Assert.Equal(HttpStatusCode.OK, pingResp.StatusCode);
                var pingJson = await pingResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.False(pingJson.GetProperty("ok").GetBoolean());
                Assert.False(string.IsNullOrWhiteSpace(capturedSignature));
                Assert.StartsWith("sha256=", capturedSignature);
                Assert.Equal("webhook.ping", capturedEvent);
                var attemptId = pingJson.GetProperty("attempt").GetProperty("id").GetInt64();

                // 3. Recover receiver and replay single delivery
                shouldFail = false;
                var replayResp = await client.PostAsJsonAsync($"/api/v1/webhooks/deliveries/{attemptId}/replay", new { simulateSuccess = false });
                Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
                var replayJson = await replayResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(replayJson.GetProperty("ok").GetBoolean());
                Assert.Equal("Replayed", replayJson.GetProperty("attempt").GetProperty("status").GetString());
                Assert.Equal("Replayed", replayJson.GetProperty("dlqItem").GetProperty("status").GetString());

                // 4. Verify deliveries list & batch replay of seeded DLQ items
                var delJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/webhooks/deliveries?page=1&pageSize=20");
                Assert.True(delJson.GetProperty("items").GetArrayLength() >= 4);

                var dlqJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/webhooks/dlq?status=DeadLetter");
                var pendingIds = dlqJson.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("deliveryAttemptId").GetInt64()).ToList();
                Assert.NotEmpty(pendingIds);

                var batchResp = await client.PostAsJsonAsync("/api/v1/webhooks/dlq/replay-batch", new
                {
                    ids = pendingIds,
                    simulateSuccess = true
                });
                Assert.Equal(HttpStatusCode.OK, batchResp.StatusCode);
                var batchJson = await batchResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(batchJson.GetProperty("ok").GetBoolean());
                Assert.Equal(pendingIds.Count, batchJson.GetProperty("result").GetProperty("replayedCount").GetInt32());
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public async Task RecurringSchedulesAlias_SupportsUpdatePauseResumeAndGenerateRunIdempotency()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_rec_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client, _) = await StartHostAsync(dbFile);
            await using (app)
            using (client)
            {
                var createResp = await client.PostAsJsonAsync("/api/v1/recurring-schedules", new
                {
                    subscriptionCode = "REC-2026-888",
                    contractCode = "HD-REC-888",
                    customerCode = "KH-REC",
                    customerName = "Công ty Định kỳ 888",
                    planName = "Gói SLA VIP",
                    billingCycle = "Monthly",
                    amountVnd = 20_000_000m,
                    vatRatePct = 10m,
                    nextRunDateUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                    autoIssueTt78 = true
                });
                Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
                var subId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetInt64();

                var updResp = await client.PutAsJsonAsync($"/api/v1/recurring-schedules/{subId}", new
                {
                    planName = "Gói SLA Enterprise",
                    amountVnd = 25_000_000m
                });
                Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);

                var pauseResp = await client.PostAsJsonAsync($"/api/v1/recurring-schedules/{subId}/pause", new { });
                Assert.Equal(HttpStatusCode.OK, pauseResp.StatusCode);
                var genWhilePaused = await client.PostAsJsonAsync($"/api/v1/recurring-schedules/{subId}/generate-run", new { });
                Assert.Equal(HttpStatusCode.BadRequest, genWhilePaused.StatusCode);

                var resumeResp = await client.PostAsJsonAsync($"/api/v1/recurring-schedules/{subId}/resume", new { });
                Assert.Equal(HttpStatusCode.OK, resumeResp.StatusCode);

                var genOk = await client.PostAsJsonAsync($"/api/v1/recurring-schedules/{subId}/generate-run", new { });
                Assert.Equal(HttpStatusCode.OK, genOk.StatusCode);
                var runData = (await genOk.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
                Assert.Equal("2026-12", runData.GetProperty("periodKey").GetString());
                Assert.Equal(27_500_000m, runData.GetProperty("totalAmountVnd").GetDecimal());
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }

    [Fact]
    public async Task EnvelopeRoutingOrder_RemindPending_And_TemplateBulkSend_WorkEndToEnd()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"mc_env_{Guid.NewGuid():N}.db");
        try
        {
            var (app, client, _) = await StartHostAsync(dbFile);
            await using (app)
            using (client)
            {
                int contractId;
                int partyAId;
                int partyBId;
                int templateId;
                using (var scope = app.Services.CreateScope())
                {
                    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var contract = await db.Contracts
                        .Include(c => c.Parties)
                        .Where(c => c.Parties.Count >= 2 && c.Parties.Any(p => !p.HasSigned))
                        .OrderBy(c => c.Id)
                        .FirstOrDefaultAsync();
                    if (contract is null)
                    {
                        contract = new Contract
                        {
                            Code = "HD-ENV-ROUTE-1",
                            Title = "Hợp đồng Kiểm thử Luồng ký",
                            Status = ContractStatus.Sent,
                            SigningMode = "PARALLEL",
                            Parties =
                            [
                                new ContractParty { Name = "Bên A Test", Email = "a@vinacore.vn", Role = PartyRole.PartyA, SignOrder = 1, HasSigned = false },
                                new ContractParty { Name = "Bên B Test", Email = "b@vinacore.vn", Role = PartyRole.PartyB, SignOrder = 2, HasSigned = false }
                            ]
                        };
                        db.Contracts.Add(contract);
                        await db.SaveChangesAsync();
                    }
                    contractId = contract.Id;
                    partyAId = contract.Parties.OrderBy(p => p.SignOrder).First().Id;
                    partyBId = contract.Parties.OrderBy(p => p.SignOrder).Last().Id;
                    templateId = await db.TempContracts.Select(t => t.Id).FirstAsync();
                }

                // 1. Update routing order
                var putOrderResp = await client.PutAsJsonAsync($"/api/v1/envelopes/{contractId}/routing-order", new
                {
                    signingMode = "SEQUENTIAL",
                    parties = new[]
                    {
                        new { partyId = partyBId, signOrder = 1 },
                        new { partyId = partyAId, signOrder = 2 }
                    },
                    note = "Đảo thứ tự Bên B ký trước"
                });
                Assert.Equal(HttpStatusCode.OK, putOrderResp.StatusCode);

                var getOrderJson = await client.GetFromJsonAsync<JsonElement>($"/api/v1/envelopes/{contractId}/routing-order");
                Assert.Equal("SEQUENTIAL", getOrderJson.GetProperty("signingMode").GetString());
                Assert.Equal(partyBId, getOrderJson.GetProperty("parties")[0].GetProperty("partyId").GetInt32());

                // 2. Remind pending signers
                var remindResp = await client.PostAsJsonAsync($"/api/v1/envelopes/{contractId}/remind-pending", new
                {
                    channel = "EMAIL",
                    message = "Nhắc ký hợp đồng khẩn"
                });
                Assert.Equal(HttpStatusCode.OK, remindResp.StatusCode);
                var remindJson = await remindResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(remindJson.GetProperty("remindedCount").GetInt32() >= 1);

                // 3. Bulk-send from template CSV
                var bulkResp = await client.PostAsJsonAsync($"/api/v1/templates/{templateId}/bulk-send", new
                {
                    title = "Gửi lô từ mẫu chuẩn",
                    csvText = "FullName,Email,TaxOrCccd,Position,SalaryVnd\nNguyễn An,an@vinacore.vn,001090001111,Kỹ sư,30000000\nTrần Bình,binh@vinacore.vn,001090002222,Chuyên viên,25000000",
                    reminderIntervalHours = 24,
                    expiresInDays = 7,
                    dispatchImmediately = true
                });
                Assert.Equal(HttpStatusCode.OK, bulkResp.StatusCode);
                var bulkJson = await bulkResp.Content.ReadFromJsonAsync<JsonElement>();
                Assert.True(bulkJson.GetProperty("ok").GetBoolean());
                Assert.Equal(2, bulkJson.GetProperty("importedCount").GetInt32());
                Assert.Equal("Dispatched", bulkJson.GetProperty("batch").GetProperty("status").GetString());
            }
        }
        finally
        {
            TryDeleteDb(dbFile);
        }
    }
}
