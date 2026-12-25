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
// Npgsql: DateTime Kind Local/Unspecified → timestamp without time zone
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

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger, string conn)
{
    await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "minicontract");
    using var scope = services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ITenantContext>().OrgId = TenantContext.DefaultOrgId;
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), services.GetRequiredService<IHostEnvironment>().IsProduction());
    logger.LogInformation("Khởi tạo cơ sở dữ liệu MiniContract hoàn tất.");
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
                    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lỗi khi seed dữ liệu PostgreSQL trên nền (lần {Attempt}/2).", attempt);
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
    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
}

app.UseFleetObs();
var activeSsoAuthority = ssoAuthority;
FleetObs.ReportLicense(activeSsoAuthority, "minicontract");
app.UseVinaSsoSilentRefresh();
app.UseAuthentication();
app.UseAuthorization();
app.Use(MiniContract.Services.AccountGate.InvokeAsync);
app.Use(AccountWriteGuard.InvokeAsync);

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

// Multi-tenant: tổ chức lấy từ khóa API thật hoặc phiên đã ký.
app.UseMiniContractTenant();

// Hai yêu cầu ghi cùng lúc hoặc trùng mã: báo để người dùng thử lại, không trả 500.
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (DbUpdateException ex) when (!ctx.Response.HasStarted)
    {
        app.Logger.LogWarning(ex, "Ghi dữ liệu không thành công {Path}", ctx.Request.Path);
        ctx.Response.StatusCode = StatusCodes.Status409Conflict;
        await ctx.Response.WriteAsJsonAsync(new { error = "Dữ liệu bị trùng mã hoặc vừa được người khác thay đổi. Hãy tải lại rồi thử lại." });
    }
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

// Đăng ký tổ chức mới — yêu cầu quyền quản trị (Admin)
app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db, ITenantContext tenant) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần nhập tên đơn vị (Name)." });
    // Người dùng MiniSSO được ghép vào tổ chức theo tên, nên chỉ đơn vị vận hành được đặt tên và tên không được trùng.
    if (tenant.OrgId != TenantContext.DefaultOrgId) return Results.Forbid();
    var lower = dto.Name.Trim().ToLowerInvariant();
    if (lower == TenantResolver.HomeTenant.ToLowerInvariant() || await db.Orgs.AnyAsync(o => o.Name.ToLower() == lower))
        return Results.Conflict(new { error = "Tên đơn vị đã tồn tại." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "ctr_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org);
    await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey, note = "Dùng Header X-Api-Key (API) hoặc cookie org_key." });
}).RequireAuthorization(p => p.RequireRole("Admin"));

// API tạo hợp đồng từ hệ thống ngoài — yêu cầu xác thực
app.MapPost("/api/contracts", async (CreateContractDto dto, IContractService svc) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title)) return Results.BadRequest(new { error = "Cần nhập tiêu đề hợp đồng (Title)." });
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

// Import hàng loạt hợp đồng nguyên tắc đại lý — yêu cầu xác thực
app.MapPost("/api/import/contracts", async (List<ImportContractDto> rows, AppDbContext db, IContractService svc) =>
{
    if (rows is null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu nhập khẩu." });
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
