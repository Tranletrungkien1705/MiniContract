using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Turbo-B Wave 3 (12 màn CHUA_CO: Sys_User, Dashboard, Notification,
/// Mst_Product/SearchProduct+OrderPO, Mst_Customer/BindDataZaloCustomerInfo, ESign)
/// VÀ toàn bộ 9 mục Audit Fix Queue W2 (case ÂM + DƯƠNG).
/// </summary>
public class TurboBWave3Tests
{
    private static async Task<(AppDbContext db, TurboBService w1, TurboBWave2Service w2, TurboBWave3Service w3, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), new TurboBWave2Service(db, tenant), new TurboBWave3Service(db), conn);
    }

    // ═══════════════════════════════════════════════════════════════════
    // PHẦN A: AUDIT FIX QUEUE W2 (9 MỤC — CASE ÂM + DƯƠNG)
    // ═══════════════════════════════════════════════════════════════════

    [Fact]
    public async Task AuditW2_StandaloneChannelSave_DoesNotWipeOtherChannels()
    {
        var (_, w1, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var before = await w1.GetChannelBundleAsync();
            var oldSms = before.Sms.SubFormCodeContractSMS;
            var oldZalo = before.Zalo.SubFormCodeContractPhone;
            Assert.False(string.IsNullOrWhiteSpace(oldSms));
            Assert.False(string.IsNullOrWhiteSpace(oldZalo));

            // Standalone Email save (scope = "EMAIL", partial = true): chỉ gửi các trường Email
            var res = await w1.SaveChannelsAsync(new ChannelSaveInput
            {
                MailFrom = "standalone@vinacore.vn",
                SubFormCodeEmailContract = before.Email.SubFormCodeEmailContract,
                SubFormCodeEmailOTP = before.Email.SubFormCodeEmailOTP,
                SubFormCodeEmailAccessKey = before.Email.SubFormCodeEmailAccessKey
            }, partial: true, validateSelectedForms: true, scope: "EMAIL");

            Assert.True(res.ok, res.msg);
            Assert.Equal("standalone@vinacore.vn", res.data.Email.MailFrom);
            Assert.Equal(oldSms, res.data.Sms.SubFormCodeContractSMS);
            Assert.Equal(oldZalo, res.data.Zalo.SubFormCodeContractPhone);
        }
    }

    [Fact]
    public async Task AuditW2_ShowDetailData_And_GetSysUser_FilteredSave_PreservesHidden_And_RecomputesMenuFunc()
    {
        var (db, _, w2, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Sys_Access/ShowDetailData: đảm bảo GRP_ADMIN & GRP_SIGNER đều đang có MENU_QL_HOP_DONG
            var init = await w2.SaveGroupsForObjectAsync("MENU_QL_HOP_DONG", ["GRP_ADMIN", "GRP_SIGNER"], "test");
            Assert.True(init.ok, init.msg);

            // Filter keyword = "GRP_SIGNER" vẫn phải trả AssignedGroupCodes chứa cả GRP_ADMIN!
            var filteredVm = await w2.GetSysAccessDetailDataAsync("MENU_QL_HOP_DONG", "GRP_SIGNER");
            Assert.Contains("GRP_ADMIN", filteredVm.AssignedGroupCodes);
            Assert.Contains("GRP_SIGNER", filteredVm.AssignedGroupCodes);

            // Save khi chỉ hiển thị GRP_SIGNER (visibleGroupCodes = ["GRP_SIGNER"]) bỏ GRP_SIGNER -> phải GIỮ NGUYÊN GRP_ADMIN
            var partialSave = await w2.SaveGroupsForObjectAsync("MENU_QL_HOP_DONG", [], "test", visibleGroupCodes: ["GRP_SIGNER"]);
            Assert.True(partialSave.ok, partialSave.msg);
            Assert.Contains(partialSave.data, x => x.GroupCode == "GRP_ADMIN");
            Assert.DoesNotContain(partialSave.data, x => x.GroupCode == "GRP_SIGNER");

            // Case âm: GroupCode không tồn tại -> fail 400
            var badGrp = await w2.SaveGroupsForObjectAsync("MENU_QL_HOP_DONG", ["GRP_NOPE_999"], "test");
            Assert.False(badGrp.ok);

            // Case âm: ObjectCode không tồn tại -> fail "Không tìm thấy..." (404)
            var badObj = await w2.SaveGroupsForObjectAsync("MENU_NOPE_999", ["GRP_ADMIN"], "test");
            Assert.False(badObj.ok);
            Assert.StartsWith("Không tìm thấy", badObj.msg);

            // Recompute FUNC khi gán/gỡ MENU cho GRP_SIGNER
            var funcOfMenu = await db.SysObjectFunctions
                .Where(x => x.MenuObjectCode == "MENU_QL_HOP_DONG")
                .Select(x => x.FunctionObjectCode)
                .ToListAsync();
            if (funcOfMenu.Count > 0)
            {
                await w2.SaveGroupsForObjectAsync("MENU_QL_HOP_DONG", ["GRP_ADMIN", "GRP_SIGNER"], "test");
                var signerAccesses = await db.SysAccesses.Where(x => x.GroupCode == "GRP_SIGNER").Select(x => x.ObjectCode).ToListAsync();
                Assert.Contains(funcOfMenu[0], signerAccesses);
            }

            // 2. Sys_Group/GetSysUser: Save với visibleUserCodes chỉ chứa "phapche@vinacore.vn" không được wipe "admin@vinacore.vn"
            var grpInit = await w2.SaveUserInGroupAsync("GRP_ADMIN", ["admin@vinacore.vn", "phapche@vinacore.vn"], null, "test");
            Assert.True(grpInit.ok, grpInit.msg);

            var grpFilteredSave = await w2.SaveUserInGroupAsync("GRP_ADMIN", [], null, "test", visibleUserCodes: ["phapche@vinacore.vn"]);
            Assert.True(grpFilteredSave.ok, grpFilteredSave.msg);
            Assert.Contains(grpFilteredSave.data, u => u.UserCode == "admin@vinacore.vn");
            Assert.DoesNotContain(grpFilteredSave.data, u => u.UserCode == "phapche@vinacore.vn");

            // Case âm: UserCode không tồn tại & GroupCode không tồn tại
            var badUser = await w2.SaveUserInGroupAsync("GRP_ADMIN", ["ghost_user@vinacore.vn"], null, "test");
            Assert.False(badUser.ok);
            var badGrpUser = await w2.SaveUserInGroupAsync("GRP_NOPE_999", ["admin@vinacore.vn"], null, "test");
            Assert.False(badGrpUser.ok);
            Assert.StartsWith("Không tìm thấy", badGrpUser.msg);
        }
    }

    [Fact]
    public async Task AuditW2_NotifyMatrix_MstFilter_And_EmptyCellsReject()
    {
        var (_, _, w2, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Filter MST thật: MST không tồn tại -> 0 user; MST thật "0100112233" -> có user
            var noMatch = await w2.GetNotifyMatrixAsync(null, "9999999999");
            Assert.Empty(noMatch.Users);
            var matched = await w2.GetNotifyMatrixAsync(null, "0100112233");
            Assert.NotEmpty(matched.Users);

            // Case âm: cells rỗng -> trả đúng mã nguồn Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid
            var emptyRes = await w2.SaveNotifyMatrixAsync([], "test");
            Assert.False(emptyRes.ok);
            Assert.Contains("Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid", emptyRes.msg);
        }
    }

    [Fact]
    public async Task AuditW2_ContractTypeInUse_DistrictWardParent_And_HierarchyCycles()
    {
        var (db, _, w2, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. ContractType đang dùng trong Contracts -> chặn xóa
            var usedType = await db.ContractTypes.FirstAsync();
            var delUsed = await w2.DeleteContractTypeAsync(usedType.Code ?? "");
            Assert.False(delUsed.ok);
            Assert.Contains("Mst_ContractType_Delete_ContractTypeUsed", delUsed.msg);

            // 2. District & Ward FK validation
            var badDist = await w2.CreateDistrictAsync(new DistrictInput { DistrictCode = "D_BAD", ProvinceCode = "PROV_NOPE", DistrictName = "X" });
            Assert.False(badDist.ok);

            // Tạo 2 tỉnh + 1 quận thuộc tỉnh A rồi gán Ward sang tỉnh B -> fail
            await w2.CreateProvinceAsync(new ProvinceInput { ProvinceCode = "P_A", ProvinceName = "Tỉnh A" });
            await w2.CreateProvinceAsync(new ProvinceInput { ProvinceCode = "P_B", ProvinceName = "Tỉnh B" });
            var okDist = await w2.CreateDistrictAsync(new DistrictInput { DistrictCode = "D_A1", ProvinceCode = "P_A", DistrictName = "Quận A1" });
            Assert.True(okDist.ok, okDist.msg);
            var badWard = await w2.CreateWardAsync(new WardInput { WardCode = "W_BAD", ProvinceCode = "P_B", DistrictCode = "D_A1", WardName = "Phường Sai Tỉnh" });
            Assert.False(badWard.ok);

            // 3. Area / CustomerGroup / CustomerSource: invalid parent + self-cycle + ancestor cycle + empty customerCodeSys
            Assert.Empty(await w2.GetCustomerInAreasAsync(null));

            var areaMissingParent = await w2.CreateAreaAsync(new AreaInput { AreaCode = "A1", AreaCodeParent = "NO_PARENT", AreaName = "A1" });
            Assert.False(areaMissingParent.ok);
            var areaSelf = await w2.CreateAreaAsync(new AreaInput { AreaCode = "A1", AreaCodeParent = "A1", AreaName = "A1" });
            Assert.False(areaSelf.ok);
            Assert.True((await w2.CreateAreaAsync(new AreaInput { AreaCode = "A1", AreaName = "A1" })).ok);
            Assert.True((await w2.CreateAreaAsync(new AreaInput { AreaCode = "A2", AreaCodeParent = "A1", AreaName = "A2" })).ok);
            var areaCycle = await w2.UpdateAreaAsync("A1", new AreaPatchInput { AreaCodeParent = "A2" });
            Assert.False(areaCycle.ok);

            var cgBad = await w2.CreateCustomerGroupAsync(new CustomerGroupW2Input { CustomerGrpCode = "CG1", CustomerGrpCodeParent = "NOPE", CustomerGrpName = "CG1" });
            Assert.False(cgBad.ok);
            var csBad = await w2.CreateCustomerSourceAsync(new CustomerSourceW2Input { CustomerSourceCode = "CS1", CustomerSourceCodeParent = "CS1", CustomerSourceName = "CS1" });
            Assert.False(csBad.ok);
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // PHẦN B: 12 MÀN TURBO-B WAVE 3 (CASE ÂM + DƯƠNG)
    // ═══════════════════════════════════════════════════════════════════

    [Fact]
    public async Task W3_SysUser_ChangePassword_CheckOld_And_StopService()
    {
        var (db, _, _, w3, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. ChangePasswordCheckOld: sai mật khẩu cũ -> ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordOld
            var wrongOld = await w3.ChangePasswordCheckOldAsync(new ChangePasswordInput
            {
                UserCode = "admin@vinacore.vn",
                PassOld = "WrongOld#999",
                PassNew = "NewPass@123",
                ConfPass = "NewPass@123"
            });
            Assert.False(wrongOld.ok);
            Assert.Contains("Sys_User_ChangePassword_InvalidPasswordOld", wrongOld.msg);

            // Đúng mật khẩu cũ ("Admin@123" seed) -> thành công
            var okOld = await w3.ChangePasswordCheckOldAsync(new ChangePasswordInput
            {
                UserCode = "admin@vinacore.vn",
                PassOld = "Admin@123",
                PassNew = "NewPass@123",
                ConfPass = "NewPass@123"
            });
            Assert.True(okOld.ok, okOld.msg);

            // ChangePassword (admin reset): mật khẩu < 6 ký tự hoặc mismatch -> lỗi, hợp lệ -> thành công
            var shortPwd = await w3.ChangePasswordAsync(new ChangePasswordInput { UserCode = "admin@vinacore.vn", PassNew = "123", ConfPass = "123" });
            Assert.False(shortPwd.ok);
            var okReset = await w3.ChangePasswordAsync(new ChangePasswordInput { UserCode = "admin@vinacore.vn", PassNew = "Reset@456", ConfPass = "Reset@456" });
            Assert.True(okReset.ok, okReset.msg);

            // 2. StopService: chặn reason "9" & chặn reason "4" có details rỗng
            var badReason = await w3.SubmitStopServiceAsync(new StopServiceInput { UserCode = "phapche@vinacore.vn", ServiceStopReason = "9" });
            Assert.False(badReason.ok);

            var emptyDetails4 = await w3.SubmitStopServiceAsync(new StopServiceInput { UserCode = "phapche@vinacore.vn", ServiceStopReason = "4", ServiceStopDetails = "   " });
            Assert.False(emptyDetails4.ok);

            // Lưu draft reason "4" có chi tiết -> partial PATCH giữ nguyên chi tiết -> Submit ngừng FlagActive
            var draft = await w3.SaveStopServiceDraftAsync(new StopServiceInput
            {
                UserCode = "phapche@vinacore.vn",
                ServiceStopReason = "4",
                ServiceStopDetails = "Chuyển công tác nội bộ",
                Remark = "Ghi chú ban đầu"
            });
            Assert.True(draft.ok, draft.msg);

            var patched = await w3.PatchStopServiceAsync(draft.data!.Id, new StopServicePatchInput { Remark = "Ghi chú mới" });
            Assert.True(patched.ok, patched.msg);
            Assert.Equal("Chuyển công tác nội bộ", patched.data!.ServiceStopDetails);
            Assert.Equal("Ghi chú mới", patched.data.Remark);

            var submitted = await w3.SubmitStopServiceAsync(new StopServiceInput
            {
                UserCode = "phapche@vinacore.vn",
                ServiceStopReason = "4",
                ServiceStopDetails = "Chuyển công tác nội bộ"
            });
            Assert.True(submitted.ok, submitted.msg);
            Assert.Equal("SUBMITTED", submitted.data!.RequestStatus);
            var userRow = await db.SysUsers.FirstAsync(x => x.UserCode == "phapche@vinacore.vn");
            Assert.False(userRow.FlagActive);
        }
    }

    [Fact]
    public async Task W3_Dashboard_LicenseFormula_And_NotificationSetting_PartialAntiWipe()
    {
        var (_, _, _, w3, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. DashboardLicense & Summary: InvoiceLicense.QtyRemain = TotalQtyIssued - TotalQtyUsed; Rpt.QtyRemain = TotalQty - TotalQtyUsed
            var upLic = await w3.UpsertLicenseAsync(new InvoiceLicenseInput
            {
                MST = "0100112233",
                TotalQty = 1000,
                TotalQtyIssued = 400,
                TotalQtyUsed = 50,
                TotalQtyCancel = 15,
                PackageId = "PKG-W3"
            });
            Assert.True(upLic.ok, upLic.msg);
            Assert.Equal(350m, upLic.data!.QtyRemain); // 400 - 50 = 350 (không trừ đúp TotalQtyCancel)

            // Partial PATCH chỉ đổi TotalQtyCancel = 25 -> giữ TotalQtyIssued=400, TotalQtyUsed=50, QtyRemain=350
            var patchLic = await w3.PatchLicenseAsync("0100112233", new InvoiceLicensePatchInput { TotalQtyCancel = 25 });
            Assert.True(patchLic.ok, patchLic.msg);
            Assert.Equal(400m, patchLic.data!.TotalQtyIssued);
            Assert.Equal(50m, patchLic.data.TotalQtyUsed);
            Assert.Equal(350m, patchLic.data.QtyRemain);

            var dash = await w3.GetDashboardAsync("0100112233");
            Assert.Equal(6, dash.SummaryRows.Count);
            Assert.All(dash.SummaryRows, r => Assert.Equal(950m, r.QtyRemain)); // TotalQty(1000) - TotalQtyUsed(50) = 950

            // 2. Notification/Setting: partial save chỉ cập nhật Sound=false, giữ nguyên Popup & Items
            var saved = await w3.SaveNotificationSettingAsync(new NotificationSettingSaveInput
            {
                UserCode = "admin@vinacore.vn",
                Sound = false
            }, partial: true);
            Assert.True(saved.ok, saved.msg);
            Assert.False(saved.data.Setting.Sound);
            Assert.True(saved.data.Setting.Popup);
            Assert.NotEmpty(saved.data.SolutionItems);
            Assert.NotEmpty(saved.data.SystemItems);
        }
    }

    [Fact]
    public async Task W3_SearchProduct_OrderPO_ZaloCustomer_And_ESignOtpFlow()
    {
        var (db, _, _, w3, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Mst_Product/SearchProduct
            var prdRes = await w3.SearchProductsPopupAsync(new ProductPopupSearchFilter { CkbProduct = true });
            Assert.NotEmpty(prdRes.Result.Items);
            Assert.All(prdRes.Result.Items, p => Assert.Equal("PRODUCT", p.ProductType));

            // 2. Mst_Product/BindDataOrd_Ord_OrderPO: công thức + partial PUT + Approve
            var poCr = await w3.CreateOrderPOAsync(new OrdOrderPOInput
            {
                OrderPONo = "PO-W3-TEST",
                AreaName = "Miền Bắc",
                mdls_DealerSubName = "Đại lý W3",
                TotalValOrdActual = 20_000_000m,
                TotalValDiscountActual = 2_000_000m,
                TotalValPaid = 5_000_000m
            });
            Assert.True(poCr.ok, poCr.msg);
            Assert.Equal(18_000_000m, poCr.data!.TotalPriceAfterDiscount);
            Assert.Equal(13_000_000m, poCr.data.TotalValRemain);

            var poPatch = await w3.UpdateOrderPOAsync("PO-W3-TEST", new OrdOrderPOPatchInput { TotalValPaid = 10_000_000m });
            Assert.True(poPatch.ok, poPatch.msg);
            Assert.Equal("Đại lý W3", poPatch.data!.mdls_DealerSubName);
            Assert.Equal(8_000_000m, poPatch.data.TotalValRemain);

            var poApprove = await w3.ApproveOrderPOAsync("PO-W3-TEST", "admin@vinacore.vn");
            Assert.True(poApprove.ok, poApprove.msg);
            Assert.Equal("APPROVE", poApprove.data!.OrdStatus);
            Assert.False((await w3.ApproveOrderPOAsync("PO-W3-TEST", "admin@vinacore.vn")).ok); // không thể duyệt lại

            // 3. Mst_Customer/BindDataZaloCustomerInfo
            var cust = await db.Customers.FirstAsync();
            var zaloUp = await w3.UpsertZaloCustomerAsync(new ZaloCustomerInput
            {
                user_id = "zl_test_w3",
                display_name = "Khách Test Zalo",
                PhoneNo = "0988777666"
            });
            Assert.True(zaloUp.ok, zaloUp.msg);
            var zaloBind = await w3.BindZaloUserToCustomerAsync(cust.CustomerCode, "zl_test_w3", "test");
            Assert.True(zaloBind.ok, zaloBind.msg);
            Assert.Equal("zl_test_w3", zaloBind.customer!.ZaloUserID);

            // 4. ESign/CustomerSign + ShowModalPopupPartySign_QRCode
            var contract = await db.Contracts.Include(c => c.Parties).FirstAsync(c => c.Status != ContractStatus.Completed && c.Status != ContractStatus.Cancelled);
            contract.FlagCheckOTP = true;
            await db.SaveChangesAsync();

            var targetParty = contract.Parties.First(p => !p.SignedAt.HasValue);
            var otpGen = await w3.GeneratePartyOtpAsync(new GeneratePartyOtpInput
            {
                ContractCode = contract.Code,
                PartyCode = targetParty.PartyCode,
                UserCodeSign = targetParty.Email ?? targetParty.Name,
                ChannelType = "EMAIL"
            });
            Assert.True(otpGen.ok, otpGen.msg);
            Assert.StartsWith("QCONTRACT|OTP|", otpGen.data!.QRCodePayload);

            // Case âm: ký với OTP sai -> từ chối
            var badSign = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput
            {
                UserToken = targetParty.UserToken!,
                ContractCode = contract.Code,
                OtpCode = "WRONG0"
            });
            Assert.False(badSign.ok);

            // Case âm: ký thiếu AccessKey (khi party có AccessKey) -> từ chối
            if (!string.IsNullOrWhiteSpace(targetParty.AccessKey))
            {
                var noAk = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput
                {
                    UserToken = targetParty.UserToken!,
                    ContractCode = contract.Code,
                    OtpCode = otpGen.data.OtpCode
                });
                Assert.False(noAk.ok);
            }

            // Case dương: ký với OTP đúng + AccessKey đúng -> thành công
            var okSign = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput
            {
                UserToken = targetParty.UserToken!,
                ContractCode = contract.Code,
                AccessKey = targetParty.AccessKey,
                OtpCode = otpGen.data.OtpCode
            });
            Assert.True(okSign.ok, okSign.msg);
            Assert.NotEqual(Wave3SigningStatus.Pending, okSign.data.Status);
        }
    }
}
