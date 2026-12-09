using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniContract.Data;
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
builder.Services.AddMiniContractVinaPlatform(conn);
builder.Services.AddHttpClient();
var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso.onrender.com";
var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET") ?? "service-secret-demo";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = ssoAuthority;
    o.RequireHttpsMetadata = ssoAuthority.StartsWith("https");
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = ssoAuthority,
        ValidateAudience = false,
        ValidateLifetime = true,
        NameClaimType = "name",
        RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken))
                ctx.Token = cookieToken;
            return Task.CompletedTask;
        }
    };
});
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
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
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
                    await InitializeDatabaseAsync(app.Services, app.Logger);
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
    await InitializeDatabaseAsync(app.Services, app.Logger);
}

app.UseFleetObs();
var activeSsoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso.onrender.com";
FleetObs.ReportLicense(activeSsoAuthority, "minicontract");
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

// Multi-tenant: org = cookie org_key (UI) hoặc header X-Api-Key (API). Đặt TRƯỚC khi dựng AppDbContext.
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/healthz"))
    {
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        if (!string.IsNullOrWhiteSpace(key))
        {
            using var lookup = app.Services.CreateScope();
            var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
            var org = await ldb.Orgs.FirstOrDefaultAsync(o => o.ApiKey == key);
            if (org != null) ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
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
app.MapGet("/healthz", () => "ok");

// Đăng ký tổ chức mới (nhận khách)
app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần Name." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "ctr_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org);
    await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey, note = "Header X-Api-Key (API) hoặc cookie org_key (UI qua /Org)." });
});

// API tạo hợp đồng từ hệ thống ngoài (VD MiniDMS tạo HĐ đại lý)
app.MapPost("/api/contracts", async (CreateContractDto dto, IContractService svc) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title)) return Results.BadRequest(new { error = "Cần Title." });
    var c = new Contract { Title = dto.Title, Body = dto.Body ?? "", Value = dto.Value, CreatedBy = "api" };
    var parties = (dto.Parties ?? []).Select(p => new ContractParty
    {
        Name = p.Name, Email = p.Email, TaxCode = p.TaxCode,
        Role = p.Role?.Equals("A", StringComparison.OrdinalIgnoreCase) == true ? PartyRole.PartyA : PartyRole.PartyB
    }).ToList();
    var id = await svc.CreateAsync(c, parties);
    var created = await svc.GetAsync(id);
    return Results.Ok(new { id, code = created!.Code, status = created.Status.ToString() });
});

// Import hàng loạt hợp đồng nguyên tắc đại lý thật từ Dlr_Contract (SQL nguồn 2010.HTC). Dedupe theo Title=DlrContractNo.
app.MapPost("/api/import/contracts", async (List<ImportContractDto> rows, AppDbContext db, IContractService svc) =>
{
    if (rows is null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu import." });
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
});

app.UseVinaCorePlatform();
app.MapControllers();
app.MapFallbackToFile("index.html");
app.Run();

record RegisterOrgDto(string Name);
record CreateContractDto(string Title, string? Body, decimal Value, List<PartyDto>? Parties);
record PartyDto(string Name, string? Email, string? TaxCode, string? Role);
record ImportContractDto(string? DlrContractNo, string? DealerCode, string? Note);
