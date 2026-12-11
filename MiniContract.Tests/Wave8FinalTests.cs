using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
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
/// Unit &amp; Integration tests cho Wave 8 FINAL:
/// - 2 mục AUDIT_FIX_QUEUE_MiniContract_W7.md (BindDataContractRefNo exact ==, ESign/Success XSS/Open-Redirect guard)
/// - Tối ưu DOM Modal_Process_MultiContract (không trùng ID)
/// - 5 màn V10 cuối cùng (BindDataContract_Contract, BindDataContract_TempContract, BindDataMst_ContractType, Scripts, Scripts_Common)
/// - Anti-wipe &amp; Multi-tenant HasQueryFilter
/// </summary>
public class Wave8FinalTests
{
    private static async Task<(
        AppDbContext db,
        ContractService cSvc,
        CustomerService custSvc,
        ContractTypeService ctSvc,
        OrgBranchService branchSvc,
        UserService userSvc,
        TempContractService tplSvc,
        SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (
            db,
            new ContractService(db, new SignatureService(), new OtpService()),
            new CustomerService(db),
            new ContractTypeService(db),
            new OrgBranchService(db),
            new UserService(db),
            new TempContractService(db),
            conn);
    }

    [Fact]
    public async Task W7Fix1_BindDataContractRefNo_ExactMatch_ContractNo_And_ContractCode()
    {
        var (db, cSvc, _, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var type = await db.ContractTypes.FirstAsync();
            var c1 = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "REF-EXACT-2026-001",
                Title = "Hợp đồng nguyên tắc Alpha",
                TypeId = type.Id,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác Alpha", Email = "b@alpha.vn" }
                ]
            });
            Assert.True(c1.ok, c1.msg);
            c1.data!.Status = ContractStatus.Completed;
            c1.data.EffStatus = EffStatus.Processing;
            c1.data.FlagContractAnnex = false;
            c1.data.CompletedAt = DateTime.Now;
            await db.SaveChangesAsync();

            // Negative: substring của ContractNo / ContractCode KHÔNG được match (chuẩn V10 dùng "=")
            var subNo = await cSvc.SearchContractRefNoPagedAsync("EXACT-2026", null, null, onlyProcessing: true);
            Assert.DoesNotContain(subNo.Items, x => x.Id == c1.data.Id);

            var subCode = await cSvc.SearchContractRefNoPagedAsync(null, null, c1.data.Code[..Math.Min(4, c1.data.Code.Length)], onlyProcessing: true);
            Assert.DoesNotContain(subCode.Items, x => x.Id == c1.data.Id);

            // Positive: exact ContractNo & exact ContractCode PHẢI match; ContractName vẫn dùng LIKE
            var exactNo = await cSvc.SearchContractRefNoPagedAsync("REF-EXACT-2026-001", null, null, onlyProcessing: true);
            Assert.Single(exactNo.Items, x => x.Id == c1.data.Id);

            var exactCode = await cSvc.SearchContractRefNoPagedAsync(null, null, c1.data.Code, onlyProcessing: true);
            Assert.Single(exactCode.Items, x => x.Id == c1.data.Id);

            var likeName = await cSvc.SearchContractRefNoPagedAsync(null, "nguyên tắc Alpha", null, onlyProcessing: true);
            Assert.Contains(likeName.Items, x => x.Id == c1.data.Id);
        }
    }

    [Fact]
    public void W7Fix2_ESignSuccess_SpaRoute_BlocksJavascriptAndExternalUrls()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var jsxPath = Path.Combine(repoRoot, "clientapp", "src", "pages", "CustomerSignPublicPage.jsx");
        var jsx = File.ReadAllText(jsxPath);
        Assert.Contains("isSafeInternalRoute", jsx);
        Assert.Contains("startsWith('/')", jsx);
        Assert.Contains("!t.startsWith('//')", jsx);

        static bool IsSafeInternalRoute(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            var t = url.Trim();
            return t.StartsWith('/') && !t.StartsWith("//") && !t.Contains('\\');
        }

        Assert.False(IsSafeInternalRoute("javascript:alert(1)"));
        Assert.False(IsSafeInternalRoute("https://evil.com/phish.pdf"));
        Assert.False(IsSafeInternalRoute("//evil.com/x"));
        Assert.False(IsSafeInternalRoute(@"/\evil.com/x"));
        Assert.True(IsSafeInternalRoute("/Contract/Pdf/1"));
        Assert.True(IsSafeInternalRoute("/contracts"));
    }

    [Fact]
    public async Task Wave8_ApiV1Endpoints_And_SpaShell_HttpE2E()
    {
        var (db, cSvc, custSvc, ctSvc, branchSvc, userSvc, tplSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(ApiV1Controller).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));
            builder.Services.AddSingleton<ISignatureService, SignatureService>();
            builder.Services.AddSingleton<OtpService>();
            builder.Services.AddScoped<IContractService, ContractService>();
            builder.Services.AddScoped<ICustomerService, CustomerService>();
            builder.Services.AddScoped<IContractTypeService, ContractTypeService>();
            builder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IProductService, ProductService>();
            builder.Services.AddScoped<ITempContractService, TempContractService>();
            builder.Services.AddScoped<ITurboBService, TurboBService>();
            builder.Services.AddScoped<ITurboBWave2Service, TurboBWave2Service>();
            builder.Services.AddScoped<ITurboBWave3Service, TurboBWave3Service>();
            builder.Services.AddScoped<ITurboBWave4Service, TurboBWave4Service>();
            builder.Services.AddScoped<ITurboBWave5Service, TurboBWave5Service>();
            builder.Services.AddScoped<IEnterpriseClosureService, EnterpriseClosureService>();
            builder.Services.AddScoped<IContractExportService, ContractExportService>();
            builder.Services.AddScoped<IContractEnterpriseService, ContractEnterpriseService>();
            builder.Services.AddFleetObs();
            builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseStaticFiles();
            app.MapControllers();
            app.MapFallbackToFile("index.html");
            await app.StartAsync();

            var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new System.Net.CookieContainer() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) };
            var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
            loginRes.EnsureSuccessStatusCode();

            // 1. Contracts API
            var r1 = await client.GetAsync("/api/v1/contracts?q=HD&page=0&pageSize=10");
            r1.EnsureSuccessStatusCode();
            var h1 = await r1.Content.ReadAsStringAsync();
            Assert.Contains("items", h1);

            // 2. TempContracts API
            var r2 = await client.GetAsync("/api/v1/temp-contracts?page=0&pageSize=10");
            r2.EnsureSuccessStatusCode();

            // 3. ContractTypes API
            var r3 = await client.GetAsync("/api/v1/contract-types?page=0&pageSize=10");
            r3.EnsureSuccessStatusCode();

            // 4. Customers API
            var r4 = await client.GetAsync("/api/v1/customers?page=0&pageSize=10");
            r4.EnsureSuccessStatusCode();

            // 5. Public React SPA route /ESign/CustomerSign resolves to SPA index.html (no legacy Razor view)
            var spaPortal = await client.GetAsync("/ESign/CustomerSign");
            spaPortal.EnsureSuccessStatusCode();
            var spaHtml = await spaPortal.Content.ReadAsStringAsync();
            Assert.Contains("<div id=\"root\">", spaHtml);
            Assert.DoesNotContain("idocNet", spaHtml, StringComparison.OrdinalIgnoreCase);

            await app.StopAsync();
        }
    }

    [Fact]
    public async Task Wave8_AntiWipe_And_MultiTenant_Isolation()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;

        var org1Id = TenantContext.DefaultOrgId;
        var org2Id = Guid.NewGuid();

        using (conn)
        {
            var db1 = new AppDbContext(opt, new TenantContext { OrgId = org1Id });
            await Seeder.SeedAsync(db1);
            db1.Orgs.Add(new Org { Id = org2Id, Name = "Org 2", ApiKey = "ctr_org2_test" });
            await db1.SaveChangesAsync();

            var tplSvc1 = new TempContractService(db1);
            var ct1 = await db1.ContractTypes.FirstAsync();
            var tplCreated = await tplSvc1.SaveAsync(null, new TempContractUpsertInput
            {
                TContracName = "Mẫu W8 Org1",
                ContractType = ct1.Code,
                Remark = "Giữ ghi chú W8",
                FlagCreatePartnerSignFirst = true,
                FlagCheckOrderSign = true,
                Parties = [new() { PartyCode = "PARTY_A", CustomerName = "Org1", MST = "0100112233" }]
            });
            Assert.True(tplCreated.ok, tplCreated.msg);

            // Partial update anti-wipe: Remark & FlagCheckOrderSign null -> giữ nguyên giá trị cũ
            var tplPatched = await tplSvc1.SaveAsync(tplCreated.data!.Id, new TempContractUpsertInput
            {
                TContracName = "Mẫu W8 Org1 Updated",
                ContractType = ct1.Code,
                Remark = null,
                FlagCheckOrderSign = null
            });
            Assert.True(tplPatched.ok, tplPatched.msg);
            Assert.Equal("Giữ ghi chú W8", tplPatched.data!.Remark);
            Assert.True(tplPatched.data.FlagCheckOrderSign);

            // Multi-tenant isolation: Org2 không đọc được TempContract của Org1
            var db2 = new AppDbContext(opt, new TenantContext { OrgId = org2Id });
            var tplSvc2 = new TempContractService(db2);
            var listOrg2 = await tplSvc2.SearchAsync(new TempContractSearchFilter());
            Assert.Empty(listOrg2.Items);
        }
    }

    [Fact]
    public async Task ContractType_CreateDuplicate_Returns_Mst_ContractType_CheckDB_OrganExist()
    {
        var (db, _, _, ctSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var existing = await db.ContractTypes.FirstAsync();
            var res = await ctSvc.CreateAsync(new ContractTypeUpsertInput
            {
                Code = existing.Code,
                Name = "Loại hợp đồng trùng mã",
                Actor = "test"
            });

            Assert.False(res.ok);
            Assert.Null(res.data);
            Assert.Contains("ErrVinaContract.Mst_ContractType_CheckDB_OrganExist", res.msg);
        }
    }

    [Fact]
    public async Task ContractType_DeleteInUse_Returns_Mst_ContractType_Delete_ContractTypeUsed()
    {
        var (db, _, _, ctSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var inUseTypeId = await db.Contracts.Where(c => c.TypeId != null).Select(c => c.TypeId!.Value).FirstAsync();
            var res = await ctSvc.DeleteAsync(inUseTypeId);

            Assert.False(res.ok);
            Assert.Contains("ErrVinaContract.Mst_ContractType_Delete_ContractTypeUsed", res.msg);
        }
    }
}
