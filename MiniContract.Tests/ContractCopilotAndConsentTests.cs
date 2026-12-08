using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniContract.Controllers;
using MiniContract.Data;
using MiniContract.Services;
using VinaCore.Core;
using Xunit;

namespace MiniContract.Tests;

public sealed class ContractCopilotAndConsentTests
{
    private static async Task<(WebApplication app, HttpClient client, SqliteConnection efConn, string dbPath)> StartServerAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minicontract_vc_{Guid.NewGuid():N}.db");
        var efConn = new SqliteConnection("DataSource=:memory:");
        await efConn.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(efConn));
        builder.Services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        builder.Services.AddSingleton<ISignatureService, SignatureService>();
        builder.Services.AddSingleton<OtpService>();
        builder.Services.AddScoped<IContractService, ContractService>();
        builder.Services.AddScoped<IContractTypeService, ContractTypeService>();
        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
        builder.Services.AddScoped<ICustomerService, CustomerService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<ITempContractService, TempContractService>();
        builder.Services.AddScoped<ITurboBService, TurboBService>();
        builder.Services.AddScoped<ITurboBWave2Service, TurboBWave2Service>();
        builder.Services.AddScoped<ITurboBWave3Service, TurboBWave3Service>();
        builder.Services.AddScoped<ITurboBWave4Service, TurboBWave4Service>();
        builder.Services.AddScoped<ITurboBWave5Service, TurboBWave5Service>();
        builder.Services.AddScoped<IEnterpriseClosureService, EnterpriseClosureService>();
        builder.Services.AddScoped<IContractExportService, ContractExportService>();
        builder.Services.AddScoped<IContractEnterpriseService, ContractEnterpriseService>();
        builder.Services.AddScoped<IContractTemplateService, ContractTemplateService>();
        builder.Services.AddScoped<INetworkProvisioningService, NetworkProvisioningService>();
        builder.Services.AddMiniContractVinaPlatform($"Data Source={dbPath}");
        builder.Services.AddControllers().AddApplicationPart(typeof(ContractAuthController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        app.UseVinaCorePlatform();
        app.MapControllers();
        await app.StartAsync();

        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
        return (app, new HttpClient(handler) { BaseAddress = new Uri(addr) }, efConn, dbPath);
    }

    private static async Task CleanupAsync(WebApplication app, HttpClient client, SqliteConnection efConn, string dbPath)
    {
        client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
        await efConn.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
    }

    [Fact]
    public async Task ConsentEndpoints_Policy_And_Accept400And200_Work()
    {
        var (app, client, efConn, dbPath) = await StartServerAsync();
        try
        {
            var policyRes = await client.GetAsync("/api/v1/consent/policy");
            Assert.Equal(HttpStatusCode.OK, policyRes.StatusCode);
            var policyJson = JsonDocument.Parse(await policyRes.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("2026.1", policyJson.GetProperty("policyVersion").GetString());

            var badRes = await client.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                userId = "phapche@htc.vn",
                email = "phapche@htc.vn",
                fullName = "Trần Minh Pháp",
                systemCode = "MiniContract",
                consentProfileAndLogin = false,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);

            var okRes = await client.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                userId = "phapche@htc.vn",
                email = "phapche@htc.vn",
                fullName = "Trần Minh Pháp",
                systemCode = "MiniContract",
                consentProfileAndLogin = true,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.OK, okRes.StatusCode);
            var okJson = JsonDocument.Parse(await okRes.Content.ReadAsStringAsync()).RootElement;
            Assert.True(okJson.GetProperty("consentProfileAndLogin").GetBoolean());
        }
        finally
        {
            await CleanupAsync(app, client, efConn, dbPath);
        }
    }

    [Fact]
    public async Task ContractCopilot_EnforcesRbac_QueriesRealDb_And_ConfirmsServiceContractDraft()
    {
        var (app, guestClient, efConn, dbPath) = await StartServerAsync();
        try
        {
            // 1. Guest meta only allows list_contract_templates
            var guestMeta = JsonDocument.Parse(await (await guestClient.GetAsync("/api/v1/copilot/meta")).Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("ContractCopilot", guestMeta.GetProperty("persona").GetProperty("botName").GetString());
            var guestTools = guestMeta.GetProperty("allowedTools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToList();
            Assert.Contains("list_contract_templates", guestTools);
            Assert.DoesNotContain("create_service_contract_draft", guestTools);

            var tplRes = await guestClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Xem danh sách mẫu hợp đồng HĐDV" });
            Assert.Equal(HttpStatusCode.OK, tplRes.StatusCode);
            Assert.Equal("list_contract_templates", JsonDocument.Parse(await tplRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            // Guest blocked from creating service contract draft -> 403
            var guestBlocked = await guestClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo hợp đồng dịch vụ nháp trị giá 60 triệu" });
            Assert.Equal(HttpStatusCode.Forbidden, guestBlocked.StatusCode);
            Assert.True(JsonDocument.Parse(await guestBlocked.Content.ReadAsStringAsync()).RootElement.GetProperty("blockedByRbac").GetBoolean());

            var addr = guestClient.BaseAddress!;

            // 2. Login as Pháp chế (phapche@htc.vn): allowed read tools, blocked from mutating create_service_contract_draft
            var legalHandler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
            using var legalClient = new HttpClient(legalHandler) { BaseAddress = addr };
            var legalLogin = await legalClient.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "phapche@htc.vn", password = "User@123" });
            Assert.Equal(HttpStatusCode.OK, legalLogin.StatusCode);

            var expRes = await legalClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Danh sách hợp đồng sắp hết hạn trong 90 ngày" });
            Assert.Equal(HttpStatusCode.OK, expRes.StatusCode);
            Assert.Equal("list_contracts_expiring", JsonDocument.Parse(await expRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            var signRes = await legalClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kiểm tra trạng thái ký các bên hợp đồng" });
            Assert.Equal(HttpStatusCode.OK, signRes.StatusCode);
            Assert.Equal("check_signing_status", JsonDocument.Parse(await signRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            var legalMutBlocked = await legalClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo hợp đồng dịch vụ nháp trị giá 80 triệu" });
            Assert.Equal(HttpStatusCode.Forbidden, legalMutBlocked.StatusCode);
            Assert.True(JsonDocument.Parse(await legalMutBlocked.Content.ReadAsStringAsync()).RootElement.GetProperty("blockedByRbac").GetBoolean());

            // 3. Login as Kinh doanh B2B (kinhdoanh@htc.vn): all 4 tools allowed + Confirm Card before write
            var salesHandler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
            using var salesClient = new HttpClient(salesHandler) { BaseAddress = addr };
            var salesLogin = await salesClient.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "kinhdoanh@htc.vn", password = "User@123" });
            Assert.Equal(HttpStatusCode.OK, salesLogin.StatusCode);

            var salesMeta = JsonDocument.Parse(await (await salesClient.GetAsync("/api/v1/copilot/meta")).Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(4, salesMeta.GetProperty("allowedTools").GetArrayLength());

            int beforeCount;
            using (var scope = app.Services.CreateScope())
            {
                beforeCount = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Contracts.CountAsync();
            }

            var stageRes = await salesClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo hợp đồng dịch vụ nháp cho Công ty DeltaTech trị giá 75000000" });
            Assert.Equal(HttpStatusCode.OK, stageRes.StatusCode);
            var stageJson = JsonDocument.Parse(await stageRes.Content.ReadAsStringAsync()).RootElement;
            var actionId = stageJson.GetProperty("pendingAction").GetProperty("actionId").GetString();
            Assert.False(string.IsNullOrWhiteSpace(actionId));

            // Not committed yet before Confirm
            using (var scope = app.Services.CreateScope())
            {
                Assert.Equal(beforeCount, await scope.ServiceProvider.GetRequiredService<AppDbContext>().Contracts.CountAsync());
            }

            // Confirm executes real DB insert
            var confirmRes = await salesClient.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
            Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);
            var confirmJson = JsonDocument.Parse(await confirmRes.Content.ReadAsStringAsync()).RootElement;
            var createdCode = confirmJson.GetProperty("entityCode").GetString();
            Assert.False(string.IsNullOrWhiteSpace(createdCode));

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                Assert.Equal(beforeCount + 1, await db.Contracts.CountAsync());
                var created = await db.Contracts.FirstOrDefaultAsync(c => c.Code == createdCode);
                Assert.NotNull(created);
                Assert.Equal(75_000_000m, created!.Value);
            }
        }
        finally
        {
            await CleanupAsync(app, guestClient, efConn, dbPath);
        }
    }
}
