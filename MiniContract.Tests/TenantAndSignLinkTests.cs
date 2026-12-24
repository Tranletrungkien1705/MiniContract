using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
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

/// <summary>Khóa mẫu công khai, link ký của khách và ranh giới giữa hai tổ chức.</summary>
public sealed class TenantAndSignLinkTests : IAsyncLifetime
{
    private static readonly Guid OrgB = Guid.NewGuid();
    private readonly string _name = $"tenant_{Guid.NewGuid():N}";
    private SqliteConnection _keep = null!;
    private WebApplication _app = null!;

    private string Cs => $"DataSource={_name};Mode=Memory;Cache=Shared";
    private AppDbContext Db(Guid org) => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Cs).Options, new TenantContext { OrgId = org });

    public async Task InitializeAsync()
    {
        _keep = new SqliteConnection(Cs);
        await _keep.OpenAsync();
        await using (var db = Db(TenantContext.DefaultOrgId))
        {
            await Seeder.SeedAsync(db);
            db.Orgs.Add(new Org { Id = OrgB, Name = "DongDo", ApiKey = "ctr_khoa_that_cua_dongdo" });
            await db.SaveChangesAsync();
        }
        await using (var db = Db(OrgB))
        {
            db.SysUsers.Add(new SysUser { UserCode = "b@dongdo.vn", UserName = "Người B", EMail = "b@dongdo.vn", UserPasswordHash = ContractActorAuth.HashPassword("matkhau-b") });
            await db.SaveChangesAsync();
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production", ApplicationName = typeof(ApiV1Controller).Assembly.GetName().Name });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(Cs));
        builder.Services.AddScoped<ITenantContext, TenantContext>();
        builder.Services.AddSingleton<ISignatureService, SignatureService>();
        builder.Services.AddSingleton<OtpService>();
        builder.Services.AddSingleton<ICache, RedisCache>();
        builder.Services.AddScoped<IContractService, ContractService>();
        builder.Services.AddScoped<ICustomerService, CustomerService>();
        builder.Services.AddScoped<IContractTypeService, ContractTypeService>();
        builder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<ITempContractService, TempContractService>();
        builder.Services.AddScoped<ITurboBService, TurboBService>();
        builder.Services.AddScoped<ITurboBWave3Service, TurboBWave3Service>();
        builder.Services.AddScoped<IContractExportService, ContractExportService>();
        builder.Services.AddMiniContractAuthentication("https://sso.invalid");
        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);
        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.UseMiniContractTenant();
        _app.MapControllers();
        await _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        await _keep.DisposeAsync();
    }

    private HttpClient Client(string? apiKey = null)
    {
        var c = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() }) { BaseAddress = new Uri(_app.Urls.First()) };
        if (apiKey is not null) c.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
        return c;
    }

    private async Task<HttpClient> LoginAsync(string user, string password, string? apiKey = null)
    {
        var c = Client(apiKey);
        (await c.PostAsJsonAsync("/api/v1/auth/login", new { userCode = user, password })).EnsureSuccessStatusCode();
        return c;
    }

    private static async Task<int[]> ContractIds(HttpClient c)
    {
        var json = await c.GetFromJsonAsync<JsonElement>("/api/v1/contracts?page=0&pageSize=100");
        return json.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetInt32()).ToArray();
    }

    private static ClaimsPrincipal Sso(string? tenant) => new(new ClaimsIdentity(tenant is null ? [] : [new Claim("tenant", tenant)], "Bearer"));

    [Fact]
    public async Task Khoa_mau_trong_ma_nguon_khong_dung_duoc_ngoai_Development()
    {
        await using var db = Db(TenantContext.DefaultOrgId);
        Assert.False(await db.Orgs.AnyAsync(o => o.ApiKey == TenantContext.DefaultApiKey)); // seeder không ghi khóa mẫu

        (await db.Orgs.SingleAsync(o => o.Id == TenantContext.DefaultOrgId)).ApiKey = TenantContext.DefaultApiKey; // DB cũ còn khóa mẫu
        await db.SaveChangesAsync();
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        Assert.Equal(Guid.Empty, await TenantResolver.ResolveAsync(db, anonymous, TenantContext.DefaultApiKey, isDevelopment: false));
        Assert.Equal(TenantContext.DefaultOrgId, await TenantResolver.ResolveAsync(db, anonymous, TenantContext.DefaultApiKey, isDevelopment: true));
        Assert.Equal(OrgB, await TenantResolver.ResolveAsync(db, anonymous, "ctr_khoa_that_cua_dongdo", isDevelopment: false));

        // Khóa mẫu không được đổi tổ chức của người đang đăng nhập.
        Assert.Equal(OrgB, await TenantResolver.ResolveAsync(db, Sso("DongDo"), TenantContext.DefaultApiKey, isDevelopment: false));
    }

    [Fact]
    public async Task To_chuc_lay_tu_phien_da_ky()
    {
        await using var db = Db(TenantContext.DefaultOrgId);
        Assert.Equal(TenantContext.DefaultOrgId, await TenantResolver.ResolveAsync(db, Sso("VinaCore"), null, false));
        Assert.Equal(OrgB, await TenantResolver.ResolveAsync(db, Sso("dongdo"), null, false));
        Assert.Equal(OrgB, await TenantResolver.ResolveAsync(db, Sso(OrgB.ToString()), null, false));
        Assert.Equal(Guid.Empty, await TenantResolver.ResolveAsync(db, Sso(null), null, false));
        Assert.Equal(Guid.Empty, await TenantResolver.ResolveAsync(db, Sso("Đơn vị lạ"), null, false));
        Assert.Equal(Guid.Empty, await TenantResolver.ResolveAsync(db, Sso(Guid.NewGuid().ToString()), null, false));

        db.Orgs.Add(new Org { Name = "DongDo", ApiKey = "ctr_trung_ten" });
        await db.SaveChangesAsync();
        Assert.Equal(Guid.Empty, await TenantResolver.ResolveAsync(db, Sso("DongDo"), null, false)); // trùng tên thì không đoán
    }

    [Fact]
    public async Task Hai_to_chuc_khong_thay_hop_dong_cua_nhau()
    {
        using var a = await LoginAsync("admin@vinacore.vn", "Admin@123");
        using var b = await LoginAsync("b@dongdo.vn", "matkhau-b");
        var ofA = await ContractIds(a);
        Assert.NotEmpty(ofA);
        Assert.Empty(await ContractIds(b));

        var created = await b.PostAsJsonAsync("/api/v1/contracts", new { title = "HĐ của DongDo", body = "Nội dung", parties = new[] { new { name = "Khách", email = "khach@dongdo.vn" } } });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var ofB = Assert.Single(await ContractIds(b));
        Assert.DoesNotContain(ofB, await ContractIds(a));
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync($"/api/v1/contracts/{ofB}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/v1/contracts/{ofA[0]}")).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?token=")]
    [InlineData("?token=TK-1-1")]
    [InlineData("?token=TOK-B-01")]
    public async Task Khach_khong_co_ma_ky_dung_thi_khong_thay_gi(string query)
    {
        using var c = Client(TenantContext.DefaultApiKey);
        var res = await c.GetAsync("/api/v1/esign/customer-sign" + query);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.DoesNotContain("@", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Khach_mo_link_ky_that_van_ky_duoc_va_chi_thay_hop_dong_cua_minh()
    {
        int id;
        string code, token;
        await using (var db = Db(TenantContext.DefaultOrgId))
        {
            var svc = new ContractService(db, new SignatureService(), new OtpService());
            id = await svc.CreateAsync(new Contract { Title = "HĐ gửi khách", Body = "Nội dung" }, [new ContractParty { Name = "Khách mua", Email = "khach@corp.vn", Role = PartyRole.PartyB }]);
            await svc.SendAsync(id);
            var c = await db.Contracts.Include(x => x.Parties).AsNoTracking().SingleAsync(x => x.Id == id);
            (code, token) = (c.Code, c.Parties.Single().UserToken!);
        }

        using var guest = Client();
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/v1/esign/customer-sign?token={code}")).StatusCode); // mã hợp đồng không phải mã ký

        var body = await guest.GetStringAsync($"/api/v1/esign/customer-sign?token={token}");
        Assert.Contains(code, body);
        Assert.DoesNotContain("userToken", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(token, body);

        // Khách đọc được nội dung trước khi ký, và chỉ bằng mã ký của mình.
        Assert.StartsWith("%PDF", await guest.GetStringAsync($"/api/v1/esign/customer-sign/pdf?token={token}"));
        foreach (var bad in new[] { "", code, "TK-sai" })
            Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/v1/esign/customer-sign/pdf?token={bad}")).StatusCode);

        var signed = await guest.PostAsJsonAsync("/api/v1/esign/customer-sign", new { userToken = token, contractCode = code });
        Assert.True(signed.IsSuccessStatusCode, await signed.Content.ReadAsStringAsync());
        Assert.False((await guest.PostAsJsonAsync("/api/v1/esign/customer-sign", new { userToken = token, contractCode = code })).IsSuccessStatusCode); // mỗi mã chỉ ký một lần

        await using var check = Db(TenantContext.DefaultOrgId);
        Assert.Equal(ContractStatus.Completed, (await check.Contracts.SingleAsync(x => x.Id == id)).Status);
    }

    [Fact]
    public async Task Ma_ky_mau_doan_duoc_bi_thay_bang_ma_ngau_nhien()
    {
        await using var db = Db(TenantContext.DefaultOrgId);
        var party = await db.Parties.FirstAsync();
        party.UserToken = $"TK-{party.Id}-{party.ContractId}";
        await db.SaveChangesAsync();
        await Seeder.ReplaceGuessableSignTokensAsync(db);
        Assert.All(await db.Parties.Select(p => p.UserToken!).ToListAsync(), t => Assert.Matches("^TK-[0-9A-Fa-f]{10,32}$", t));

        var kept = party.UserToken;
        await Seeder.ReplaceGuessableSignTokensAsync(db);
        Assert.Equal(kept, (await db.Parties.AsNoTracking().SingleAsync(p => p.Id == party.Id)).UserToken); // chạy lại không đổi mã đã gửi khách
    }

    [Theory]
    [InlineData("/api/v1/consent/accept", false)]
    [InlineData("/api/v1/consent/revoke", false)]
    [InlineData("/api/v1/auth/logout", false)]
    [InlineData("/api/v1/users", true)]
    [InlineData("/api/contracts", true)]
    public void Chua_co_to_chuc_van_ghi_duoc_dong_thuan_cua_minh(string path, bool needsOrg) =>
        Assert.Equal(needsOrg, TenantResolver.NeedsOrg(path));
}
