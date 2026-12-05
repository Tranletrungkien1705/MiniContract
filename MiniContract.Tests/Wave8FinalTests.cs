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
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@htc.vn" },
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
    public async Task W7Fix2_ESignSuccess_BlocksJavascriptAndExternalUrls()
    {
        var (db, cSvc, _, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var c = await db.Contracts.FirstAsync();
            var ctrl = new ESignController(cSvc);

            // Negative 1: javascript:alert(1)
            var rJs = Assert.IsType<ViewResult>(await ctrl.Success("success", c.Id, null, null, "javascript:alert(1)"));
            var urlJs = rJs.ViewData["UrlFile"] as string;
            Assert.NotNull(urlJs);
            Assert.DoesNotContain("javascript:", urlJs, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith("/", urlJs);

            // Negative 2: https://evil.com
            var rExt = Assert.IsType<ViewResult>(await ctrl.Success("success", c.Id, null, null, "https://evil.com/phish.pdf"));
            var urlExt = rExt.ViewData["UrlFile"] as string;
            Assert.NotNull(urlExt);
            Assert.DoesNotContain("evil.com", urlExt, StringComparison.OrdinalIgnoreCase);
            Assert.StartsWith("/", urlExt);

            // Negative 3: protocol-relative //evil.com & backslash /\evil.com
            var rSlash = Assert.IsType<ViewResult>(await ctrl.Success("success", c.Id, null, null, "//evil.com/x"));
            Assert.DoesNotContain("evil.com", rSlash.ViewData["UrlFile"] as string ?? "");

            var rBackslash = Assert.IsType<ViewResult>(await ctrl.Success("success", c.Id, null, null, @"/\evil.com/x"));
            Assert.DoesNotContain("evil.com", rBackslash.ViewData["UrlFile"] as string ?? "");

            // Positive: local path hợp lệ được chấp nhận
            var rOk = Assert.IsType<ViewResult>(await ctrl.Success("success", c.Id, null, null, $"/Contract/Pdf/{c.Id}"));
            Assert.Equal($"/Contract/Pdf/{c.Id}", rOk.ViewData["UrlFile"]);
        }
    }

    [Fact]
    public async Task Wave8_FiveRemainingV10Screens_And_DomCleanliness_HttpE2E()
    {
        var (db, cSvc, custSvc, ctSvc, branchSvc, userSvc, tplSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(ContractController).Assembly.GetName().Name
            });
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            builder.Services.AddScoped(_ => db);
            builder.Services.AddScoped<IContractService>(_ => cSvc);
            builder.Services.AddScoped<ICustomerService>(_ => custSvc);
            builder.Services.AddScoped<IContractTypeService>(_ => ctSvc);
            builder.Services.AddScoped<IOrgBranchService>(_ => branchSvc);
            builder.Services.AddScoped<IUserService>(_ => userSvc);
            builder.Services.AddScoped<ITempContractService>(_ => tplSvc);
            builder.Services.AddControllersWithViews().AddApplicationPart(typeof(ContractController).Assembly);

            await using var app = builder.Build();
            app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
            await app.StartAsync();

            using var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

            // 1. BindDataContract_Contract (full + partial + V10 route alias)
            var r1 = await client.GetAsync("/Contract/BindDataContract_Contract?q=HD&page=0&pageSize=10");
            r1.EnsureSuccessStatusCode();
            var h1 = await r1.Content.ReadAsStringAsync();
            Assert.Contains("port 1:1 Contract_Contract/BindDataContract_Contract.cshtml — Contract_Contract", h1);
            Assert.DoesNotContain("onclick=", h1, StringComparison.OrdinalIgnoreCase);

            var r1Alias = await client.GetAsync("/Contract_Contract/BindDataContract_Contract?partial=true");
            r1Alias.EnsureSuccessStatusCode();
            var h1Partial = await r1Alias.Content.ReadAsStringAsync();
            Assert.Contains("port 1:1 Contract_Contract/BindDataContract_Contract.cshtml — Contract_Contract", h1Partial);

            // 2. BindDataContract_TempContract (full + V10 route alias)
            var r2 = await client.GetAsync("/TempContract/BindDataContract_TempContract?flagActive=1");
            r2.EnsureSuccessStatusCode();
            var h2 = await r2.Content.ReadAsStringAsync();
            Assert.Contains("port 1:1 Contract_TempContract/BindDataContract_TempContract.cshtml — Contract_TempContract", h2);
            Assert.DoesNotContain("ondblclick=", h2, StringComparison.OrdinalIgnoreCase);

            var r2Alias = await client.GetAsync("/Contract_TempContract/BindDataContract_TempContract?partial=true");
            r2Alias.EnsureSuccessStatusCode();

            // 3. BindDataMst_ContractType (full + V10 route alias)
            var r3 = await client.GetAsync("/ContractType/BindDataMst_ContractType?flagActive=1");
            r3.EnsureSuccessStatusCode();
            var h3 = await r3.Content.ReadAsStringAsync();
            Assert.Contains("port 1:1 Mst_ContractType/BindDataMst_ContractType.cshtml — Mst_ContractType", h3);
            Assert.DoesNotContain("onclick=", h3, StringComparison.OrdinalIgnoreCase);

            var r3Alias = await client.GetAsync("/Mst_ContractType/BindDataMst_ContractType?partial=true");
            r3Alias.EnsureSuccessStatusCode();

            // 4. Scripts.cshtml
            var r4 = await client.GetAsync("/Contract/Scripts");
            r4.EnsureSuccessStatusCode();
            var h4 = await r4.Content.ReadAsStringAsync();
            Assert.Contains("port 1:1 Contract_Contract/Scripts.cshtml — Contract_Contract", h4);
            Assert.Contains("window.sigListInit", h4);
            Assert.Contains("window.signCommon", h4);
            Assert.Contains("window.fnBrowserDetect", h4);

            var r4Alias = await client.GetAsync("/Contract_Contract/Scripts?partial=true");
            r4Alias.EnsureSuccessStatusCode();

            // 5. Scripts_Common.cshtml
            var r5 = await client.GetAsync("/Contract/Scripts_Common");
            r5.EnsureSuccessStatusCode();
            var h5 = await r5.Content.ReadAsStringAsync();
            Assert.Contains("port 1:1 Contract_Contract/Scripts_Common.cshtml — Contract_Contract", h5);
            Assert.Contains("window.checkContractTabs", h5);
            Assert.Contains("window.CheckForm", h5);
            Assert.Contains("window.getSavingContractData", h5);
            Assert.DoesNotContain(".innerHTML", h5);

            var r5Alias = await client.GetAsync("/Contract_Contract/Scripts_Common?partial=true");
            r5Alias.EnsureSuccessStatusCode();

            // 6. DOM Cleanliness: Modal_Process_MultiContract không trùng id wrapper/partial
            var rModal = await client.GetAsync("/Contract/Modal_Process_MultiContract");
            rModal.EnsureSuccessStatusCode();
            var hModal = await rModal.Content.ReadAsStringAsync();
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(hModal, @"id=""ShowPopupProcess_MultiContract"""));
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(hModal, @"id=""ShowPopUp_SignAndSend_MultiContract_Process"""));
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(hModal, @"id=""myBar"""));

            // 7. ESign/Success HTTP check với XSS payload
            var rXss = await client.GetAsync("/ESign/Success?urlFile=javascript:alert(1)");
            rXss.EnsureSuccessStatusCode();
            var hXss = await rXss.Content.ReadAsStringAsync();
            Assert.DoesNotContain("data-file-url=\"javascript:", hXss, StringComparison.OrdinalIgnoreCase);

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
            Assert.Contains("ErridnQContract.Mst_ContractType_CheckDB_OrganExist", res.msg);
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
            Assert.Contains("ErridnQContract.Mst_ContractType_Delete_ContractTypeUsed", res.msg);
        }
    }
}
