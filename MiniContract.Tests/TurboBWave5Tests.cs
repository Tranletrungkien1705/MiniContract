using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Turbo-B Wave 5 FINAL (9 màn CHUA_CO + 2 mục vá Audit W4) — case ÂM + DƯƠNG + Anti-Wipe.
/// </summary>
public class TurboBWave5Tests
{
    private static async Task<(AppDbContext db, TurboBWave4Service w4, TurboBWave5Service w5, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (db, new TurboBWave4Service(db, tenant), new TurboBWave5Service(db), conn);
    }

    [Fact]
    public async Task W4_AuditFix_AdditionalInfo_EmailValidation_And_DynamicClear_And_Modals_AntiWipe()
    {
        var (_, w4, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var created = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCode = "KH-W4FIX-01",
                CustomerName = "Công ty Audit Fix W4",
                CustomerType = "CN",
                FlagActive = true
            }, partial: false, standalone: true);
            Assert.True(created.ok, created.msg);
            var sys = created.data!.Customer.CustomerCodeSys;

            // Audit Fix 1a: ContactEmail hợp lệ nhưng InvoiceEmailSend="bad" PHẢI trả lỗi
            var badInvEmail = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput
            {
                CustomerCodeSys = sys,
                ContactEmail = "valid@htc.vn",
                CustomerEmail = "valid2@htc.vn",
                InvoiceEmailSend = "bad-email"
            }, partial: true);
            Assert.False(badInvEmail.ok);
            Assert.Contains("ErridQContract.Mst_Customer_Update", badInvEmail.msg);

            // CustomerEmail="bad" độc lập cũng phải lỗi
            var badCustEmail = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput
            {
                CustomerCodeSys = sys,
                ContactEmail = "valid@htc.vn",
                CustomerEmail = "not_valid"
            }, partial: true);
            Assert.False(badCustEmail.ok);

            // Lưu trường động ban đầu
            var savedDyn = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput
            {
                CustomerCodeSys = sys,
                ContactEmail = "valid@htc.vn",
                InvoiceEmailSend = "inv@htc.vn",
                DynamicValues = new Dictionary<string, string> { ["NGANH_NGHE"] = "Kinh doanh", ["QUY_MO"] = "100" }
            }, partial: false);
            Assert.True(savedDyn.ok, savedDyn.msg);
            Assert.Equal(2, savedDyn.data!.CustomDataDict.Count);

            // Anti-wipe khi partial == true và DynamicValues == null -> vẫn giữ nguyên 2 trường động
            var partialKeep = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput
            {
                CustomerCodeSys = sys,
                BankName = "Vietcombank",
                DynamicValues = null
            }, partial: true);
            Assert.True(partialKeep.ok, partialKeep.msg);
            Assert.Equal("Kinh doanh", partialKeep.data!.CustomDataDict["NGANH_NGHE"]);

            // Cho phép xóa trắng trường động khi partial == false (web form submit rỗng)
            var cleared = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput
            {
                CustomerCodeSys = sys,
                DynamicValues = new Dictionary<string, string>()
            }, partial: false);
            Assert.True(cleared.ok, cleared.msg);
            Assert.Empty(cleared.data!.CustomDataDict);

            // Audit Fix 2: Modals Customer_DynamicField_Update chống wipe ControlType/DataType/FlagActive
            var dynCreated = await w4.CreateCustomerDynamicFieldAsync(new CustomerDynamicFieldInput
            {
                Code = "DYN_KEEP_W4",
                Title = "Trường số nguyên",
                ControlType = 3,
                DataType = 2,
                FlagActive = false
            });
            Assert.True(dynCreated.ok, dynCreated.msg);

            var dynPartialUpd = await w4.UpdateCustomerDynamicFieldAsync("DYN_KEEP_W4", new CustomerDynamicFieldInput
            {
                Title = "Trường số nguyên mới"
                // ControlType = null, DataType = null, FlagActive = null
            });
            Assert.True(dynPartialUpd.ok, dynPartialUpd.msg);
            Assert.Equal("Trường số nguyên mới", dynPartialUpd.data!.Title);
            Assert.Equal(3, dynPartialUpd.data.ControlType);
            Assert.Equal(2, dynPartialUpd.data.DataType);
            Assert.False(dynPartialUpd.data.FlagActive);
        }
    }

    [Fact]
    public async Task MstProduct_LoadData_Positive_Negative_And_AntiWipe()
    {
        var (db, _, w5, conn) = await NewEnvAsync();
        using (conn)
        {
            var root = await db.Products.OrderBy(x => x.Id).FirstAsync(x => x.ProductLevelSys == "ROOTPRD");
            var page = await w5.GetProductLoadDataAsync(null, null, null, root.ProductCode, "1");
            Assert.NotEmpty(page.BaseItems);

            // Negative: empty ProductName on create
            var badName = await w5.UpsertProductVariantAsync(new ProductLoadDataUpsertInput
            {
                ProductCodeRoot = root.ProductCode,
                ProductName = ""
            }, partial: false);
            Assert.False(badName.ok);
            Assert.Contains("ErridQContract.Mst_Product_Create_InvalidProductName", badName.msg);

            // Negative: missing root
            var badRoot = await w5.UpsertProductVariantAsync(new ProductLoadDataUpsertInput
            {
                ProductCodeRoot = "ROOT_MISSING",
                ProductName = "Biến thể X"
            }, partial: false);
            Assert.False(badRoot.ok);
            Assert.Contains("ErridQContract.Mst_Product_CheckDB_ProductNotFound", badRoot.msg);

            // Positive create L2PRD variant
            var created = await w5.UpsertProductVariantAsync(new ProductLoadDataUpsertInput
            {
                ProductCode = "PRD-W5-L2-01",
                ProductCodeUser = "SP-THUNG-01",
                ProductCodeRoot = root.ProductCode,
                ProductLevelSys = "L2PRD",
                ProductName = "Hàng W5 Thùng 24",
                UnitCode = "Thùng",
                ValConvert = 24m,
                UPBuy = 240000m,
                UPSell = 300000m,
                FlagBuy = true,
                FlagSell = false,
                FlagActive = true
            }, partial: false);
            Assert.True(created.ok, created.msg);

            // Partial PUT anti-wipe: chỉ sửa UPSell, giữ nguyên ProductName, UnitCode, FlagSell=false
            var updated = await w5.UpsertProductVariantAsync(new ProductLoadDataUpsertInput
            {
                ProductCode = "PRD-W5-L2-01",
                UPSell = 320000m
            }, partial: true);
            Assert.True(updated.ok, updated.msg);
            Assert.Equal("Hàng W5 Thùng 24", updated.data!.Product.ProductName);
            Assert.Equal("Thùng", updated.data.Product.UnitCode);
            Assert.False(updated.data.Product.FlagSell);
            Assert.Equal(320000m, updated.data.Product.UPSell);

            // Exact == lookup check
            var exactMiss = await w5.GetProductUnitByExactCodeAsync("PRD-W5-L2-0");
            Assert.False(exactMiss.ok);
            var exactHit = await w5.GetProductUnitByExactCodeAsync("PRD-W5-L2-01");
            Assert.True(exactHit.ok);
        }
    }

    [Fact]
    public async Task LoadContract_ContractParty_And_Modal_Mst_Customer_Positive_And_Negative()
    {
        var (db, _, w5, conn) = await NewEnvAsync();
        using (conn)
        {
            var contract = await db.Contracts.OrderBy(x => x.Id).FirstAsync();

            // Negative: missing contract
            var badContract = await w5.SaveContractPartyAsync(new ContractPartyW5Input
            {
                ContractCode = "HD-NOPE-999",
                PartyCode = "PARTY_C",
                CustomerName = "Đối tác C"
            }, partial: false);
            Assert.False(badContract.ok);
            Assert.Contains("ErridQContract.Contract_Contract_CheckDB_OrganNotFound", badContract.msg);

            // Positive create PARTY_C
            var created = await w5.SaveContractPartyAsync(new ContractPartyW5Input
            {
                ContractCode = contract.Code,
                PartyCode = "PARTY_C",
                PartyName = "Bên C",
                CustomerName = "Công ty TNHH Bên C",
                MST = "0108889991",
                UserNameSign = "Phạm Văn C",
                SignPosition = "Phó Giám đốc",
                CustomerEmail = "benc@example.com",
                ValContract = 5000000m,
                ValPaymented = 1500000m,
                BankName = "BIDV",
                BankAccountNo = "123456789"
            }, partial: false);
            Assert.True(created.ok, created.msg);
            Assert.Equal(3500000m, created.data!.Party.ValRemain);

            // Duplicate PARTY_C -> fail
            var dup = await w5.SaveContractPartyAsync(new ContractPartyW5Input
            {
                ContractCode = contract.Code,
                PartyCode = "PARTY_C",
                CustomerName = "Dup"
            }, partial: false);
            Assert.False(dup.ok);
            Assert.Contains("ErridQContract.Contract_ContractParty_CheckDB_OrganExist", dup.msg);

            // Partial PUT anti-wipe: chỉ update BankName, không wipe CustomerName, ValContract, SignPosition
            var patched = await w5.SaveContractPartyAsync(new ContractPartyW5Input
            {
                Id = created.data.Party.Id,
                BankName = "ACB"
            }, partial: true);
            Assert.True(patched.ok, patched.msg);
            Assert.Equal("Công ty TNHH Bên C", patched.data!.Party.CustomerName);
            Assert.Equal(5000000m, patched.data.Party.ValContract);
            Assert.Equal("Phó Giám đốc", patched.data.Extended.SignPosition);
            Assert.Equal("ACB", patched.data.Party.BankName);

            // Modal_Mst_Customer: negative (empty selection & missing customer)
            var emptyAssign = await w5.AssignCustomersToPartyAsync(new ModalAssignCustomerInput
            {
                ContractCode = contract.Code,
                CtLevel = 4,
                CustomerCodeSysList = []
            });
            Assert.False(emptyAssign.ok);
            Assert.Contains("ErridQContract.Contract_ContractParty_UpdateX", emptyAssign.msg);

            var missAssign = await w5.AssignCustomersToPartyAsync(new ModalAssignCustomerInput
            {
                ContractCode = contract.Code,
                CtLevel = 4,
                CustomerCodeSysList = ["KH-NOT-EXIST"]
            });
            Assert.False(missAssign.ok);
            Assert.Contains("ErridQContract.Mst_Customer_CheckDB_CustomerNotFound", missAssign.msg);

            // Positive assign customer to PARTY_D (level 4)
            var cust = await db.Customers.OrderBy(x => x.Id).FirstAsync();
            var okAssign = await w5.AssignCustomersToPartyAsync(new ModalAssignCustomerInput
            {
                ContractCode = contract.Code,
                CtLevel = 4,
                CustomerCodeSysList = [cust.CustomerCodeSys],
                Actor = "test"
            });
            Assert.True(okAssign.ok, okAssign.msg);
            Assert.Single(okAssign.assigned);
            Assert.Equal("PARTY_D", okAssign.assigned[0].Party.PartyCode);
            Assert.True(await db.ContractPartyUsers.AnyAsync(u => u.ContractCode == contract.Code && u.PartyCode == "PARTY_D"));
        }
    }

    [Fact]
    public async Task ScriptsPdfMulti_And_Template_Positive_And_Negative()
    {
        var (db, _, w5, conn) = await NewEnvAsync();
        using (conn)
        {
            var contract = await db.Contracts.OrderBy(x => x.Id).FirstAsync();

            // Negative Scripts_Pdf_Multi: empty ElementType / invalid ElementType / missing ParamContractCode
            var badNullType = await w5.SavePdfElementConfigAsync(new PdfElementConfigInput
            {
                ContractCode = contract.Code,
                ElementID = "EL_BAD_1",
                ElementType = null
            }, partial: false);
            Assert.False(badNullType.ok);
            Assert.Contains("ErridQContract.Contract_ContractElementX_IsNullElementType", badNullType.msg);

            var badInvalidType = await w5.SavePdfElementConfigAsync(new PdfElementConfigInput
            {
                ContractCode = contract.Code,
                ElementID = "EL_BAD_2",
                ElementType = "INVALID_TYPE"
            }, partial: false);
            Assert.False(badInvalidType.ok);
            Assert.Contains("ErridQContract.Contract_ContractElementX_InvalidElementType", badInvalidType.msg);

            var badParam = await w5.SavePdfElementConfigAsync(new PdfElementConfigInput
            {
                ContractCode = contract.Code,
                ElementID = "EL_BAD_3",
                ElementType = "TEXT",
                ParamContractCode = "NO_SUCH_PARAM"
            }, partial: false);
            Assert.False(badParam.ok);
            Assert.Contains("ErridQContract.Contract_ContractElementX_InvalidParamContractCode", badParam.msg);

            // Positive PdfMultiRow + partial PUT
            var rowCreated = await w5.UpsertPdfMultiRowAsync(new PdfMultiRowInput
            {
                ContractCode = contract.Code,
                BatchGuid = "BATCH-W5-TEST",
                UserNameSign = "Người Ký Lô W5",
                UserEmail = "w5batch@example.com",
                ParamsJson = "[{\"key\":\"CONTRACTNO\",\"value\":\"HD-W5-99\"}]"
            }, partial: false);
            Assert.True(rowCreated.ok, rowCreated.msg);

            var rowPatched = await w5.UpsertPdfMultiRowAsync(new PdfMultiRowInput
            {
                Id = rowCreated.data!.Id,
                ContractCode = contract.Code,
                UserEmail = "w5batch-updated@example.com"
            }, partial: true);
            Assert.True(rowPatched.ok, rowPatched.msg);
            Assert.Equal("Người Ký Lô W5", rowPatched.data!.UserNameSign);
            Assert.Equal("w5batch-updated@example.com", rowPatched.data.UserEmail);

            // Template: SignatureTemplate create + partial update + ParamContractElement
            var badSig = await w5.SaveSignatureTemplateAsync(new SignatureTemplateInput { FullName = "" }, partial: false);
            Assert.False(badSig.ok);

            var sigOk = await w5.SaveSignatureTemplateAsync(new SignatureTemplateInput
            {
                TemplateCode = "SIG_W5_TEST",
                FullName = "Nguyễn Văn W5",
                Position = "Trưởng phòng",
                WorkUnit = "Khối CNTT",
                ElementType = "DIGITAL"
            }, partial: false);
            Assert.True(sigOk.ok, sigOk.msg);

            var sigPatched = await w5.SaveSignatureTemplateAsync(new SignatureTemplateInput
            {
                TemplateCode = "SIG_W5_TEST",
                Email = "w5sig@htc.vn"
            }, partial: true);
            Assert.True(sigPatched.ok, sigPatched.msg);
            Assert.Equal("Nguyễn Văn W5", sigPatched.data!.FullName);
            Assert.Equal("w5sig@htc.vn", sigPatched.data.Email);

            var paramOk = await w5.SaveParamContractElementAsync(new ParamContractElementInput
            {
                ParamContractCode = "2_ADDRESS",
                ParamContractName = "CustomerAddress",
                ParamContractType = "TEXT",
                ParamContractDes = "Địa chỉ Bên B"
            }, partial: false);
            Assert.True(paramOk.ok, paramOk.msg);
        }
    }

    [Fact]
    public async Task Idealer_4_Surveys_SafeUrl_Config_And_Dispatch_Positive_And_Negative()
    {
        var (_, _, w5, conn) = await NewEnvAsync();
        using (conn)
        {
            foreach (var dealer in new[] { "DONGANH", "HAIPHONG", "LAMKINH", "NINHBINH" })
            {
                var vm = await w5.GetIdealerSurveyPageAsync(dealer, "SV 01&x=<script>", "HD-2026-0001", "KH001");
                Assert.Equal(dealer, vm.Config.DealerCode);
                Assert.DoesNotContain("<script>", vm.ComputedRedirectUrl);
                Assert.Contains("ID=SV%2001%26x%3D%3Cscript%3E", vm.ComputedRedirectUrl);
            }

            // Negative: javascript: URL XSS rejected
            var badUrl = await w5.UpdateIdealerConfigAsync("DONGANH", new IdealerConfigPatchInput
            {
                SurveyDomainUrl = "javascript:alert(1)"
            });
            Assert.False(badUrl.ok);
            Assert.Contains("ErridQContract.Contract_Contract_UpdateFilePath", badUrl.msg);

            // Negative: empty SurveyId on dispatch
            var badDispatch = await w5.RecordIdealerDispatchAsync(new IdealerDispatchInput
            {
                DealerCode = "HAIPHONG",
                SurveyId = ""
            });
            Assert.False(badDispatch.ok);

            // Positive config partial update & dispatch
            var okCfg = await w5.UpdateIdealerConfigAsync("LAMKINH", new IdealerConfigPatchInput
            {
                Description = "Cập nhật mô tả Lam Kinh W5"
            });
            Assert.True(okCfg.ok, okCfg.msg);
            Assert.Equal("http://khaosat.hyundai-lamkinh.vn/", okCfg.data!.SurveyDomainUrl);

            var okDispatch = await w5.RecordIdealerDispatchAsync(new IdealerDispatchInput
            {
                DealerCode = "NINHBINH",
                SurveyId = "NB-2026-88",
                CustomerName = "Khách hàng Ninh Bình",
                PhoneNo = "0988111222"
            });
            Assert.True(okDispatch.ok, okDispatch.msg);
            Assert.Equal("http://khaosat.hyundai-ninhbinh.vn/?ID=NB-2026-88", okDispatch.data!.RedirectUrl);
        }
    }
}
