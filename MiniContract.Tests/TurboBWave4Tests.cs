using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Turbo-B Wave 4 (12 màn CHUA_CO: Home About/Contact,
/// Mst_Customer MainInformation/AdditionalInformation/Modals,
/// Mst_Product GetBOM/ProductOtherInformation, Mst_Channel_Info,
/// EmailContent GuiDoiTac/GuiOTP/KetThucHD, ESign Notification) — case ÂM + DƯƠNG.
/// </summary>
public class TurboBWave4Tests
{
    private static async Task<(AppDbContext db, TurboBService w1, TurboBWave4Service w4, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), new TurboBWave4Service(db, tenant), conn);
    }

    [Fact]
    public async Task Home_About_And_Contact_Positive_And_Negative()
    {
        var (_, _, w4, conn) = await NewEnvAsync();
        using (conn)
        {
            var about = await w4.GetHomeAboutAsync();
            Assert.Equal("Your application description page.", about.Message);
            Assert.True(about.ContractCount > 0);
            Assert.True(about.CustomerCount > 0);
            Assert.True(about.ProductCount > 0);

            // Negative: invalid email / empty fields
            var badEmpty = await w4.CreateContactInquiryAsync(new HomeContactInput { FullName = "", Email = "a@b.vn", Message = "Hi" });
            Assert.False(badEmpty.ok);
            var badEmail = await w4.CreateContactInquiryAsync(new HomeContactInput { FullName = "Kien", Email = "not-an-email", Message = "Hi" });
            Assert.False(badEmail.ok);

            // Positive
            var ok = await w4.CreateContactInquiryAsync(new HomeContactInput
            {
                FullName = "Nguyễn Trung Kiên",
                Email = "kien@vinacore.vn",
                Phone = "0909111222",
                Subject = "Tư vấn W4",
                Message = "Cần kiểm tra API tích hợp.",
                Actor = "test"
            });
            Assert.True(ok.ok, ok.msg);
            var contactVm = await w4.GetHomeContactAsync();
            Assert.Contains(contactVm.Inquiries, x => x.Email == "kien@vinacore.vn" && x.Subject == "Tư vấn W4");
        }
    }

    [Fact]
    public async Task Customer_MainInformation_And_AdditionalInformation_AntiWipe_Positive_And_Negative()
    {
        var (db, _, w4, conn) = await NewEnvAsync();
        using (conn)
        {
            // Negative create cases
            var noCode = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput { CustomerCode = "", CustomerName = "Test" }, false, true);
            Assert.False(noCode.ok);
            Assert.Contains("ErrVinaContract.Mst_Customer_Create_InvalidCtmCode", noCode.msg);

            var noName = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput { CustomerCode = "KH-W4-01", CustomerName = "" }, false, true);
            Assert.False(noName.ok);
            Assert.Contains("ErrVinaContract.Mst_Customer_Create_InvalidCtmName", noName.msg);

            var badType = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput { CustomerCode = "KH-W4-01", CustomerName = "A", CustomerType = "INVALID_TYPE" }, false, true);
            Assert.False(badType.ok);
            Assert.Contains("ErrVinaContract.Mst_Customer_Create_InvalidCtmType", badType.msg);

            // Positive create via MainInformation
            var created = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCode = "KH-W4-01",
                CustomerName = "Công ty Wave 4",
                CustomerType = "CN",
                CustomerMobilePhone = "0988777666",
                FlagDealer = true,
                FlagActive = true,
                Network_NNTFullName = "Chi nhánh Hà Nội",
                Actor = "test"
            }, partial: false, standalone: true);
            Assert.True(created.ok, created.msg);
            var sysCode = created.data!.Customer.CustomerCodeSys;

            // Duplicate exact CustomerCode -> fail
            var dup = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput { CustomerCode = "KH-W4-01", CustomerName = "Dup" }, false, true);
            Assert.False(dup.ok);
            Assert.Contains("ErrVinaContract.Mst_Customer_CheckDB_CustomerExist", dup.msg);

            // Negative AdditionalInformation: missing customer & bad email
            var missingAdd = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput { CustomerCodeSys = "SYS-NOPE" }, true);
            Assert.False(missingAdd.ok);
            Assert.Contains("ErrVinaContract.Mst_Customer_CheckDB_CustomerNotFound", missingAdd.msg);

            var badAddEmail = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput { CustomerCodeSys = sysCode, ContactEmail = "bad" }, true);
            Assert.False(badAddEmail.ok);

            // Positive AdditionalInformation save
            var addSaved = await w4.SaveCustomerAdditionalInfoAsync(new CustomerAdditionalInfoInput
            {
                CustomerCodeSys = sysCode,
                RepresentName = "Lê Văn A",
                BankAccountNo = "1900123456789",
                BankName = "Techcombank",
                ContactEmail = "contact@wave4.vn",
                InvoiceCustomerName = "Công ty Wave 4 HĐ",
                MST = "0109998887",
                GovIDCardDate = "2022-01-15",
                GLN = "8939998887776",
                DynamicValues = new Dictionary<string, string> { ["NGANH_NGHE"] = "Phần mềm" },
                Actor = "test"
            }, partial: false);
            Assert.True(addSaved.ok, addSaved.msg);

            // Anti-wipe 1: AdditionalInformation MUST NOT wipe MainInformation (CustomerName, FlagDealer, Network_NNTFullName)
            Assert.Equal("Công ty Wave 4", addSaved.data!.Customer.CustomerName);
            Assert.True(addSaved.data.Customer.FlagDealer);
            Assert.Equal("Chi nhánh Hà Nội", addSaved.data.Extended.Network_NNTFullName);

            // Anti-wipe 2: Standalone MainInformation update MUST NOT wipe AdditionalInformation (BankAccountNo, InvoiceCustomerName, DynamicValues)
            var mainUpdated = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput
            {
                CustomerCodeSys = sysCode,
                CustomerName = "Công ty Wave 4 Updated",
                FlagDealer = false,
                FlagSupplier = true,
                FlagActive = true
            }, partial: false, standalone: true);
            Assert.True(mainUpdated.ok, mainUpdated.msg);
            Assert.Equal("1900123456789", mainUpdated.data!.Customer.BankAccountNo);
            Assert.Equal("Công ty Wave 4 HĐ", mainUpdated.data.Customer.InvoiceCustomerName);
            Assert.Equal("Phần mềm", mainUpdated.data.CustomDataDict["NGANH_NGHE"]);
            Assert.Equal("8939998887776", mainUpdated.data.Extended.GLN);
            Assert.False(mainUpdated.data.Customer.FlagDealer);
            Assert.True(mainUpdated.data.Customer.FlagSupplier);

            // Exact == lookup check: KH-W4-0 must not return KH-W4-01
            var exactMiss = await w4.GetCustomerWave4Async(customerCode: "KH-W4-0");
            Assert.True(exactMiss.IsCreate);
            Assert.Equal(0, exactMiss.Customer.Id);
            Assert.True(await db.Customers.AnyAsync(x => x.CustomerCode == "KH-W4-01"));
        }
    }

    [Fact]
    public async Task Customer_Modals_DynamicFields_Check_And_QuickAdd_Positive_And_Negative()
    {
        var (_, _, w4, conn) = await NewEnvAsync();
        using (conn)
        {
            // DynamicField negative & positive
            var badDyn = await w4.CreateCustomerDynamicFieldAsync(new CustomerDynamicFieldInput { Code = "X", Title = "" });
            Assert.False(badDyn.ok);
            Assert.Contains("ErridnDMS.Customer_DynamicField_Create_InvalidOrganName", badDyn.msg);

            var okDyn = await w4.CreateCustomerDynamicFieldAsync(new CustomerDynamicFieldInput { Code = "W4_FIELD", Title = "Trường W4", ControlType = 1, DataType = 1 });
            Assert.True(okDyn.ok, okDyn.msg);

            var dupDyn = await w4.CreateCustomerDynamicFieldAsync(new CustomerDynamicFieldInput { Code = "W4_FIELD", Title = "Dup" });
            Assert.False(dupDyn.ok);
            Assert.Contains("ErridnDMS.Customer_DynamicField_CheckDB_OrganExist", dupDyn.msg);

            var updMiss = await w4.UpdateCustomerDynamicFieldAsync("NOPE_FIELD", new CustomerDynamicFieldInput { Title = "X" });
            Assert.False(updMiss.ok);
            Assert.Contains("ErridnDMS.Customer_DynamicField_CheckDB_OrganNotFound", updMiss.msg);

            var updOk = await w4.UpdateCustomerDynamicFieldAsync("W4_FIELD", new CustomerDynamicFieldInput { Title = "Trường W4 Mới" });
            Assert.True(updOk.ok, updOk.msg);
            Assert.Equal("Trường W4 Mới", updOk.data!.Title);

            // Customer_Check duplicate detection
            var dupCreate = await w4.SaveCustomerMainInfoAsync(new CustomerMainInfoInput { CustomerCode = "KH-DUP-1", CustomerName = "KH Dup", CustomerMobilePhone = "0912345678", FlagActive = true }, false, true);
            Assert.True(dupCreate.ok, dupCreate.msg);
            var hit = await w4.CheckCustomerDuplicateAsync(new CustomerCheckInput { CustomerMobilePhone = "0912345678" });
            Assert.Equal("1", hit.Action);
            Assert.Equal("KH-DUP-1", hit.CustomerCode);

            var selfIgnored = await w4.CheckCustomerDuplicateAsync(new CustomerCheckInput { CustomerCodeSys = "SYS-KH-DUP-1", CustomerMobilePhone = "0912345678" });
            Assert.Equal("0", selfIgnored.Action);

            // QuickAdd negative + positive
            var badGrp = await w4.QuickAddCustomerGroupAsync(new QuickCustomerGroupInput { CustomerGrpName = "" });
            Assert.False(badGrp.ok);
            Assert.Contains("ErrProductCenter.Mst_CustomerGroup_Create_InvalidOrganName", badGrp.msg);
            var okGrp = await w4.QuickAddCustomerGroupAsync(new QuickCustomerGroupInput { CustomerGrpCode = "GRP_W4", CustomerGrpName = "Nhóm W4" });
            Assert.True(okGrp.ok, okGrp.msg);

            var badSrc = await w4.QuickAddCustomerSourceAsync(new QuickCustomerSourceInput { CustomerSourceName = "" });
            Assert.False(badSrc.ok);
            Assert.Contains("ErrProductCenter.Mst_CustomerSource_Create_InvalidOrganName", badSrc.msg);
            var okSrc = await w4.QuickAddCustomerSourceAsync(new QuickCustomerSourceInput { CustomerSourceCode = "SRC_W4", CustomerSourceName = "Nguồn W4" });
            Assert.True(okSrc.ok, okSrc.msg);

            var badArea = await w4.QuickAddAreaAsync(new QuickAreaInput { AreaName = "" });
            Assert.False(badArea.ok);
            Assert.Contains("ErridnDMS.Mst_Area_Create_InvalidAreaName", badArea.msg);
            var okArea = await w4.QuickAddAreaAsync(new QuickAreaInput { AreaCode = "AREA_W4", AreaName = "Khu vực W4" });
            Assert.True(okArea.ok, okArea.msg);
        }
    }

    [Fact]
    public async Task Product_GetBOM_And_ProductOtherInformation_AntiWipe_Positive_And_Negative()
    {
        var (db, _, w4, conn) = await NewEnvAsync();
        using (conn)
        {
            var prods = await db.Products.Where(x => x.ProductLevelSys == "ROOTPRD").OrderBy(x => x.Id).ToListAsync();
            Assert.True(prods.Count >= 2);
            var parent = prods[0];
            var comp = prods[1];

            // BOM negative cases
            var missParent = await w4.UpsertBomItemAsync(new PrdBomUpsertInput { ProductCodeParent = "NOPE_PRD", ProductCode = comp.ProductCode, Qty = 1 });
            Assert.False(missParent.ok);
            Assert.Contains("ErrVinaContract.Mst_Product_CheckDB_ProductNotFound", missParent.msg);

            var missComp = await w4.UpsertBomItemAsync(new PrdBomUpsertInput { ProductCodeParent = parent.ProductCode, ProductCode = "NOPE_COMP", Qty = 1 });
            Assert.False(missComp.ok);
            Assert.Contains("ErrVinaContract.Mst_Product_Update_Input_Prd_BOMTblNotFound", missComp.msg);

            var selfRef = await w4.UpsertBomItemAsync(new PrdBomUpsertInput { ProductCodeParent = parent.ProductCode, ProductCode = parent.ProductCode, Qty = 1 });
            Assert.False(selfRef.ok);
            Assert.Contains("ErrVinaContract.Mst_Product_Update_InvalidCOMBO", selfRef.msg);

            var badQty = await w4.UpsertBomItemAsync(new PrdBomUpsertInput { ProductCodeParent = parent.ProductCode, ProductCode = comp.ProductCode, Qty = 0 });
            Assert.False(badQty.ok);
            Assert.Contains("ErrVinaContract.Mst_Product_Update_InvalidCOMBO", badQty.msg);

            // BOM positive upsert + delete
            var okBom = await w4.UpsertBomItemAsync(new PrdBomUpsertInput { ProductCodeParent = parent.ProductCode, ProductCode = comp.ProductCode, Qty = 3.5m });
            Assert.True(okBom.ok, okBom.msg);
            var bomPage = await w4.GetBomPageAsync(parent.ProductCode);
            Assert.Contains(bomPage.BomItems, x => x.ProductCode == comp.ProductCode && x.Qty == 3.5m);

            var delBom = await w4.DeleteBomItemAsync(parent.ProductCode, comp.ProductCode);
            Assert.True(delBom.ok, delBom.msg);
            var delMiss = await w4.DeleteBomItemAsync(parent.ProductCode, comp.ProductCode);
            Assert.False(delMiss.ok);

            // ProductOtherInformation negative + anti-wipe positive
            var missOther = await w4.SaveProductOtherInfoAsync(new ProductOtherInfoInput { ProductCode = "NOPE_PRD" }, true);
            Assert.False(missOther.ok);
            Assert.Contains("ErrVinaContract.Mst_Product_CheckDB_ProductNotFound", missOther.msg);

            var oldName = parent.ProductName;
            var oldSell = parent.UPSell;
            var okOther = await w4.SaveProductOtherInfoAsync(new ProductOtherInfoInput
            {
                ProductCode = parent.ProductCode,
                ProductNameEN = "QContract Pro Package",
                ProductOrigin = "Việt Nam",
                FlagSerial = true,
                FlagLot = false,
                ProductIntro = "Mô tả chi tiết W4",
                CustomField1 = "CF1-W4"
            }, partial: false);
            Assert.True(okOther.ok, okOther.msg);
            Assert.Equal(oldName, okOther.data!.ProductName);
            Assert.Equal(oldSell, okOther.data.UPSell);
            Assert.Equal("Việt Nam", okOther.data.ProductOrigin);
            Assert.True(okOther.data.FlagSerial);

            // Partial PUT anti-wipe: sending only ProductQuyCach must preserve ProductOrigin
            var partialOther = await w4.SaveProductOtherInfoAsync(new ProductOtherInfoInput
            {
                ProductCode = parent.ProductCode,
                ProductQuyCach = "Hộp 10 chiếc"
            }, partial: true);
            Assert.True(partialOther.ok, partialOther.msg);
            Assert.Equal("Việt Nam", partialOther.data!.ProductOrigin);
            Assert.Equal("Hộp 10 chiếc", partialOther.data.ProductQuyCach);
        }
    }

    [Fact]
    public async Task ChannelInfo_EmailContent_And_ESignNotification_Positive_And_Negative()
    {
        var (db, w1, w4, conn) = await NewEnvAsync();
        using (conn)
        {
            // Mst_Channel_Info: negative invalid channel
            var badCh = await w4.SaveChannelInfoAsync(new ChannelInfoPatchInput { ChannelTypeOTP = "CARRIER_PIGEON" }, true);
            Assert.False(badCh.ok);
            Assert.Contains("ErrVinaContract.Mst_ChannelType_CheckDB_ChannelTypeNotFound", badCh.msg);

            var beforeBundle = await w1.GetChannelBundleAsync();
            var oldMailFrom = beforeBundle.Email.MailFrom;
            var okCh = await w4.SaveChannelInfoAsync(new ChannelInfoPatchInput { ChannelTypeOTP = "SMS", ChannelTypeContract = "EMAIL" }, true);
            Assert.True(okCh.ok, okCh.msg);
            Assert.Equal("SMS", okCh.data!.Channel.ChannelTypeOTP);
            Assert.Equal(oldMailFrom, okCh.data.Email.MailFrom); // anti-wipe Email/SMS/Zalo

            // EmailContent: negative & positive (GuiDoiTac, GuiOTP, KetThucHD)
            var badTpl = await w4.DispatchEmailContentAsync(new EmailContentRenderInput { TemplateType = "UnknownTpl" });
            Assert.False(badTpl.ok);

            var badContract = await w4.DispatchEmailContentAsync(new EmailContentRenderInput { TemplateType = "GuiDoiTac", ContractCode = "HD-NOPE" });
            Assert.False(badContract.ok);
            Assert.Contains("ErrVinaContract.Contract_Contract_CheckDB_OrganNotFound", badContract.msg);

            var firstContract = await db.Contracts.FirstAsync();
            foreach (var tpl in new[] { "GuiDoiTac", "GuiOTP", "KetThucHD" })
            {
                var sent = await w4.DispatchEmailContentAsync(new EmailContentRenderInput
                {
                    TemplateType = tpl,
                    ContractCode = firstContract.Code,
                    CustomerName = "<Script>Đối tác A",
                    RecipientEmail = "partner@vinacore.vn",
                    OtpCode = "991122",
                    FinishCustomerName = "Bên A",
                    SendNow = true,
                    Actor = "test"
                });
                Assert.True(sent.ok, sent.msg);
                Assert.Equal("SENT", sent.data!.DispatchStatus);
                Assert.DoesNotContain("<Script>", sent.data.RenderedHtml); // HTML-encoded
            }

            // ESign Notification: negative & positive
            var badNotif = await w4.CreateESignNotificationAsync(new ESignNotificationInput { ContractCode = "HD-NOPE", MessageCode = "error-signer-not-valid" });
            Assert.False(badNotif.ok);
            Assert.Contains("ErrVinaContract.Contract_Contract_CheckDB_OrganNotFound", badNotif.msg);

            var okNotif = await w4.CreateESignNotificationAsync(new ESignNotificationInput
            {
                ContractCode = firstContract.Code,
                PartyCode = "PARTY_B",
                MessageCode = "error-signer-not-valid",
                Actor = "test"
            });
            Assert.True(okNotif.ok, okNotif.msg);
            Assert.Equal("Không tìm thấy thông tin đối tác ký", okNotif.data!.MessageText);

            var resolved = await w4.ResolveESignNotificationAsync(okNotif.data.Id, "test");
            Assert.True(resolved.ok, resolved.msg);
            Assert.True(resolved.data!.IsResolved);

            var resolveMiss = await w4.ResolveESignNotificationAsync(999999);
            Assert.False(resolveMiss.ok);
            Assert.Contains("ErrVinaContract.Contract_ContractParty_CheckDB_OrganNotFound", resolveMiss.msg);

            // Idempotent Migration re-run check
            await TurboBWave4Seeder.SeedAsync(db);
        }
    }

    [Fact]
    public async Task AuditW3_FourFixes_ChannelZalo_GetSysUser_OtpTtl_DashboardFormula()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        using (conn)
        {
            var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
            var db = new AppDbContext(opt, tenant);
            await Seeder.SeedAsync(db);
            var w1 = new TurboBService(db);
            var w2 = new TurboBWave2Service(db, tenant);
            var w3 = new TurboBWave3Service(db);

            // 1. Standalone ChannelZalo (scope = "ZALO") không wipe SubFormCodeAccessKey*
            var beforeZ = await w1.GetChannelBundleAsync();
            var akUid = beforeZ.ZaloUserIdContractForms.First().SubFormCode;
            var akPhone = beforeZ.ZaloZnsContractForms.First().SubFormCode;
            var preSet = await w1.SaveChannelsAsync(new ChannelSaveInput
            {
                SubFormCodeAccessKeyZaloUserId = akUid,
                SubFormCodeAccessKeyPhone = akPhone
            }, partial: true, validateSelectedForms: false, scope: "ZALO");
            Assert.True(preSet.ok, preSet.msg);

            var standaloneZalo = await w1.SaveChannelsAsync(new ChannelSaveInput
            {
                SubFormCodeContractPhone = beforeZ.Zalo.SubFormCodeContractPhone,
                SubFormCodeOTP = beforeZ.Zalo.SubFormCodeOTP
                // SubFormCodeAccessKey* cố ý để null như form standalone BindDataMst_ChannelZalo
            }, partial: true, validateSelectedForms: true, scope: "ZALO");
            Assert.True(standaloneZalo.ok, standaloneZalo.msg);
            Assert.Equal(akUid, standaloneZalo.data.Zalo.SubFormCodeAccessKeyZaloUserId);
            Assert.Equal(akPhone, standaloneZalo.data.Zalo.SubFormCodeAccessKeyPhone);

            // 2. GetSysUser: scoped=true với visibleUserCodes rỗng -> từ chối 400, không wipe thành viên nhóm
            await w2.SaveUserInGroupAsync("GRP_ADMIN", ["admin@vinacore.vn"], null, "test");
            var rejectScopedEmpty = await w2.SaveUserInGroupAsync("GRP_ADMIN", [], null, "test", visibleUserCodes: [], scoped: true);
            Assert.False(rejectScopedEmpty.ok);
            var stillInGrp = await db.SysUserInGroups.Where(x => x.GroupCode == "GRP_ADMIN").ToListAsync();
            Assert.Contains(stillInGrp, x => x.UserCode == "admin@vinacore.vn");

            // 3. ESign OTP: mã lỗi thật V10 + TTL 2 phút + VerifyPartyOtpAsync (rỗng / sai / hết hạn / đúng)
            var genEmpty = await w3.GeneratePartyOtpAsync(new GeneratePartyOtpInput { ContractCode = "" });
            Assert.False(genEmpty.ok);
            Assert.Contains("ErrVinaContract.Contract_ContractVerifyOtp_SaveX_InvalidTContractCode", genEmpty.msg);

            var contract = await db.Contracts.Include(c => c.Parties).FirstAsync();
            var otpRes = await w3.GeneratePartyOtpAsync(new GeneratePartyOtpInput { ContractCode = contract.Code, UserCodeSign = "partner@vinacore.vn" });
            Assert.True(otpRes.ok, otpRes.msg);
            var ttlSeconds = (otpRes.data!.EndDate - otpRes.data.CreatedDate).TotalSeconds;
            Assert.InRange(ttlSeconds, 115, 125); // đúng 2 phút (120s)

            var verifyNoContract = await w3.VerifyPartyOtpAsync("", "partner@vinacore.vn", otpRes.data.OtpCode);
            Assert.False(verifyNoContract.ok);
            Assert.Contains("ErrVinaContract.Contract_ContractVerifyOtp_SaveX_InvalidTContractCode", verifyNoContract.msg);

            var verifyNullOtp = await w3.VerifyPartyOtpAsync(contract.Code, "partner@vinacore.vn", "");
            Assert.False(verifyNullOtp.ok);
            Assert.Contains("ErrVinaContract.Contract_Contract_PartySignX_OtpCodeNull", verifyNullOtp.msg);

            var verifyWrongOtp = await w3.VerifyPartyOtpAsync(contract.Code, "partner@vinacore.vn", "BAD999");
            Assert.False(verifyWrongOtp.ok);
            Assert.Contains("ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode", verifyWrongOtp.msg);

            // Hết hạn OTP (>2 phút)
            otpRes.data.EndDate = DateTime.UtcNow.AddSeconds(-5);
            await db.SaveChangesAsync();
            var verifyExpired = await w3.VerifyPartyOtpAsync(contract.Code, "partner@vinacore.vn", otpRes.data.OtpCode);
            Assert.False(verifyExpired.ok);
            Assert.Contains("ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode", verifyExpired.msg);

            // 4. Dashboard: không trừ đúp TotalQtyCancel
            var licRes = await w3.UpsertLicenseAsync(new InvoiceLicenseInput
            {
                MST = "0100112233",
                TotalQty = 1000,
                TotalQtyIssued = 500,
                TotalQtyUsed = 40,
                TotalQtyCancel = 10
            });
            Assert.True(licRes.ok, licRes.msg);
            Assert.Equal(460m, licRes.data!.QtyRemain); // 500 - 40 = 460
            var dash = await w3.GetDashboardAsync("0100112233");
            Assert.All(dash.SummaryRows, r => Assert.Equal(960m, r.QtyRemain)); // 1000 - 40 = 960
        }
    }
}
