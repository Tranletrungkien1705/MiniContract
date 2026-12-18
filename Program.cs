using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniContract.Data;
using MiniContract.Endpoints;
using MiniContract.Models;
using MiniContract.Services;
using Serilog;
using VinaCore.Core;
using VinaCore.Core.Auth;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
// Npgsql: DateTime Kind Local/Unspecified â†’ timestamp without time zone
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
FleetObs.ConfigureLogger("minicontract");
ContractExportService.EnsureFontResolver();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=minicontract.db";
var usePostgres = DbUtil.IsPostgres(conn);
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddScoped<ITenantContext, TenantContext>();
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
builder.Services.AddScoped<ISubscriptionBillingService, SubscriptionBillingService>();
builder.Services.AddScoped<IDunningService, DunningService>();
builder.Services.AddScoped<IWebhookDlqService, WebhookDlqService>();
builder.Services.AddScoped<IBrevoEmailService, BrevoEmailService>();
builder.Services.AddScoped<IContractSignatureFieldsService, ContractSignatureFieldsService>();
builder.Services.AddHostedService<EnvelopeExpiryAndReminderWorker>();
builder.Services.AddHostedService<OverdueReminderWorker>();
builder.Services.AddHostedService<AutoRenewalWorker>();
builder.Services.AddMiniContractVinaPlatform(conn);
builder.Services.AddHttpClient();
var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY");
if (string.IsNullOrWhiteSpace(ssoAuthority))
{
    if (builder.Environment.IsProduction())
        throw new InvalidOperationException("SSO_AUTHORITY is required in Production (no default MiniSSO host).");
    ssoAuthority = "http://localhost:5099";
}
var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? string.Empty;
builder.Services.AddMiniContractAuthentication(ssoAuthority);
builder.Services.AddAuthorization();
builder.Services.AddFleetObs();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddControllers();

var app = builder.Build();
app.UseForwardedHeaders();

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger)
{
    using var scope = services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    logger.LogInformation("Khá»Ÿi táº¡o cÆ¡ sá»Ÿ dá»¯ liá»‡u MiniContract hoĂ n táº¥t.");
}

if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    await InitializeDatabaseAsync(app.Services, app.Logger);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lá»—i khi seed dá»¯ liá»‡u PostgreSQL trĂªn ná»n (láº§n {Attempt}/2).", attempt);
                    if (attempt < 2)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(3));
                    }
                }
            }
        });
    });
}
else
{
    await InitializeDatabaseAsync(app.Services, app.Logger);
}

app.UseFleetObs();
var activeSsoAuthority = ssoAuthority;
FleetObs.ReportLicense(activeSsoAuthority, "minicontract");
app.UseVinaSsoSilentRefresh();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/whoami", (ClaimsPrincipal u) => Results.Ok(new
{
    app = "minicontract",
    sub = u.FindFirst("sub")?.Value,
    name = u.Identity?.Name ?? u.FindFirst("name")?.Value,
    email = u.FindFirst("email")?.Value,
    tenant = u.FindFirst("tenant")?.Value,
    roles = u.FindAll("role").Select(c => c.Value)
})).RequireAuthorization();

app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = activeSsoAuthority;
    o.LegacyPasswordClientSecret = ssoClientSecret;
});

// Multi-tenant: chá»‰ gĂ¡n OrgId khi cĂ³ X-Api-Key/cookie org_key há»£p lá»‡ hoáº·c phiĂªn Ä‘Ă£ xĂ¡c thá»±c.
// Request áº©n danh khĂ´ng tá»± rÆ¡i vĂ o DefaultOrgId.
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/healthz") && !ctx.Request.Path.StartsWithSegments("/health"))
    {
        var tenant = ctx.RequestServices.GetRequiredService<ITenantContext>();
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        if (!string.IsNullOrWhiteSpace(key))
        {
            using var lookup = app.Services.CreateScope();
            var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
            var org = await ldb.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.ApiKey == key);
            if (org != null) tenant.OrgId = org.Id;
        }
        else if (ctx.User.Identity?.IsAuthenticated == true)
        {
            tenant.OrgId = TenantContext.DefaultOrgId;
        }
    }
    await next();
});

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/healthz", () => "ok").AllowAnonymous();
app.MapGet("/health", () => Results.Ok(new { status = "ok", app = "minicontract" })).AllowAnonymous();

// ÄÄƒng kĂ½ tá»• chá»©c má»›i â€” yĂªu cáº§u quyá»n quáº£n trá»‹ (Admin)
app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cáº§n nháº­p tĂªn Ä‘Æ¡n vá»‹ (Name)." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "ctr_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org);
    await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey, note = "DĂ¹ng Header X-Api-Key (API) hoáº·c cookie org_key." });
}).RequireAuthorization(p => p.RequireRole("Admin"));

// API táº¡o há»£p Ä‘á»“ng tá»« há»‡ thá»‘ng ngoĂ i â€” yĂªu cáº§u xĂ¡c thá»±c
app.MapPost("/api/contracts", async (CreateContractDto dto, IContractService svc) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title)) return Results.BadRequest(new { error = "Cáº§n nháº­p tiĂªu Ä‘á» há»£p Ä‘á»“ng (Title)." });
    var c = new Contract { Title = dto.Title, Body = dto.Body ?? "", Value = dto.Value, CreatedBy = "api" };
    var parties = (dto.Parties ?? []).Select(p => new ContractParty
    {
        Name = p.Name, Email = p.Email, TaxCode = p.TaxCode,
        Role = p.Role?.Equals("A", StringComparison.OrdinalIgnoreCase) == true ? PartyRole.PartyA : PartyRole.PartyB
    }).ToList();
    var id = await svc.CreateAsync(c, parties);
    var created = await svc.GetAsync(id);
    return Results.Ok(new { id, code = created!.Code, status = created.Status.ToString() });
}).RequireAuthorization();

// Import hĂ ng loáº¡t há»£p Ä‘á»“ng nguyĂªn táº¯c Ä‘áº¡i lĂ½ â€” yĂªu cáº§u xĂ¡c thá»±c
app.MapPost("/api/import/contracts", async (List<ImportContractDto> rows, AppDbContext db, IContractService svc) =>
{
    if (rows is null || rows.Count == 0) return Results.BadRequest(new { error = "KhĂ´ng cĂ³ dá»¯ liá»‡u nháº­p kháº©u." });
    int added = 0, skipped = 0;
    foreach (var r in rows)
    {
        if (string.IsNullOrWhiteSpace(r.DlrContractNo) || string.IsNullOrWhiteSpace(r.DealerCode)) { skipped++; continue; }
        if (await db.Contracts.AnyAsync(c => c.Title == r.DlrContractNo)) { skipped++; continue; }
        var c = new Contract { Title = r.DlrContractNo, Body = r.Note ?? "", Value = 0, CreatedBy = "import" };
        var parties = new List<ContractParty> { new() { Name = r.DealerCode, Role = PartyRole.PartyB } };
        await svc.CreateAsync(c, parties);
        added++;
    }
    return Results.Ok(new { added, skipped, total = rows.Count });
}).RequireAuthorization();

app.UseVinaCorePlatform();
app.MapBulkEnvelopeEndpoints(conn);
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();

record RegisterOrgDto(string Name);
record CreateContractDto(string Title, string? Body, decimal Value, List<PartyDto>? Parties);
record PartyDto(string Name, string? Email, string? TaxCode, string? Role);
record ImportContractDto(string? DlrContractNo, string? DealerCode, string? Note);
