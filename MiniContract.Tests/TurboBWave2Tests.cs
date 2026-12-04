using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Turbo-B Wave 2 (12 màn LoadData*, Sys_Access/ShowDetailData,
/// Sys_Group/GetSysUser, Map_UserInNotifyType) + các điểm vá Audit Queue W1.
/// </summary>
public class TurboBWave2Tests
{
    private static async Task<(AppDbContext db, TurboBService w1, TurboBWave2Service w2, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), new TurboBWave2Service(db, tenant), conn);
    }

    [Fact]
    public async Task W1_AuditFixes_Channel_SubmissionForm_SysAccessUnion_And_GetSysObjectFilter()
    {
        var (db, w1, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Mst_Channel: validate ChannelTypeAccessKey, SubFormCode* Active, và lưu 5 cột Zalo
            var badAk = await w1.SaveChannelsAsync(new ChannelSaveInput { ChannelTypeAccessKey = "FAX" }, partial: true);
            Assert.False(badAk.ok);

            var badSub = await w1.SaveChannelsAsync(new ChannelSaveInput { SubFormCodeEmailAccessKey = "KHONG_TON_TAI" }, partial: true);
            Assert.False(badSub.ok);

            var goodZalo = await w1.SaveChannelsAsync(new ChannelSaveInput
            {
                AccessCode = "AC-1",
                AppSecret = "SEC-1",
                AccessCodeVerify = "VER-1",
                AccessToken = "AT-1",
                RefreshToken = "RT-1"
            }, partial: true);
            Assert.True(goodZalo.ok, goodZalo.msg);
            Assert.Equal("AC-1", goodZalo.data.Zalo.AccessCode);
            Assert.Equal("SEC-1", goodZalo.data.Zalo.AppSecret);
            Assert.Equal("VER-1", goodZalo.data.Zalo.AccessCodeVerify);
            Assert.Equal("AT-1", goodZalo.data.Zalo.AccessToken);
            Assert.Equal("RT-1", goodZalo.data.Zalo.RefreshToken);

            // 2. Mst_SubmissionForm: clear ParamValue khi SYS, clear ParamContractCode khi INPUT, và guard AccessKey khi Delete
            var crZns = await w1.CreateSubmissionFormAsync(new SubmissionFormUpsertInput
            {
                SubFormCode = "SUB-ZNS-MIX",
                SubFormName = "ZNS Mix",
                ChannelType = "ZALO",
                BulletinType = "CONTRACT",
                IDZNS = "ZNS-HD-001",
                ZnsParams =
                [
                    new SubmissionFormZnsItemInput { ParamContractCodeZNS = "p_sys", SourceDataType = "SYS", ParamContractCode = "CUSTOMERNAME", ParamValue = "SHOULD_CLEAR" },
                    new SubmissionFormZnsItemInput { ParamContractCodeZNS = "p_inp", SourceDataType = "INPUT", ParamContractCode = "SHOULD_CLEAR", ParamValue = "1900-1111" }
                ]
            });
            Assert.True(crZns.ok, crZns.msg);
            var dtl = await w1.GetSubmissionFormDetailAsync("SUB-ZNS-MIX");
            var pSys = dtl!.ZnsParams.Single(x => x.ParamContractCodeZNS == "p_sys");
            var pInp = dtl.ZnsParams.Single(x => x.ParamContractCodeZNS == "p_inp");
            Assert.Equal("CUSTOMERNAME", pSys.ParamContractCode);
            Assert.Null(pSys.ParamValue);
            Assert.Null(pInp.ParamContractCode);
            Assert.Equal("1900-1111", pInp.ParamValue);

            // Gán SUB-ZNS-MIX vào SubFormCodeAccessKeyPhone -> không được phép xóa
            var assignAk = await w1.SaveChannelsAsync(new ChannelSaveInput { SubFormCodeAccessKeyPhone = "SUB-ZNS-MIX" }, partial: true);
            Assert.True(assignAk.ok);
            var delBlocked = await w1.DeleteSubmissionFormAsync("SUB-ZNS-MIX");
            Assert.False(delBlocked.ok);

            // 3. Sys_Group/GetSysObject: không trả về ObjectType == FUNC
            var grpVm = await w1.GetGroupObjectsAssignmentAsync("GRP_ADMIN");
            Assert.DoesNotContain(grpVm.AllObjects, o => o.ObjectType == "FUNC");

            // 4. Sys_Access/SaveMenuFunctionsAsync: union không xóa nhầm FUNC đang dùng chung bởi Menu khác của nhóm
            await w1.SaveMenuFunctionsAsync("MENU_QL_MAU_ND_GUI", ["BTN_CONTRACT_CREATE", "BTN_SUBMISSION_FORM_SAVE"], "test");
            await w1.SaveGroupObjectsAsync("GRP_LEGAL", ["MENU_QL_HOP_DONG", "MENU_QL_MAU_ND_GUI"], "test");
            // Gỡ BTN_CONTRACT_CREATE khỏi MENU_QL_MAU_ND_GUI -> GRP_LEGAL vẫn còn BTN_CONTRACT_CREATE vì MENU_QL_HOP_DONG vẫn có
            await w1.SaveMenuFunctionsAsync("MENU_QL_MAU_ND_GUI", ["BTN_SUBMISSION_FORM_SAVE"], "test");
            Assert.True(await db.SysAccesses.AnyAsync(x => x.GroupCode == "GRP_LEGAL" && x.ObjectCode == "BTN_CONTRACT_CREATE"));
        }
    }

    [Fact]
    public async Task Wave2_Geography_And_ContractType_Crud_PartialPatch_And_LikeEscape()
    {
        var (_, _, w2, conn) = await NewEnvAsync();
        using (conn)
        {
            // Province
            var crProv = await w2.CreateProvinceAsync(new ProvinceInput { ProvinceCode = "99", ProvinceName = "Tỉnh Test_99", FlagActive = true });
            Assert.True(crProv.ok, crProv.msg);
            var provSearch = await w2.SearchProvincesAsync("Test_99", true);
            Assert.Single(provSearch.Items);
            Assert.Equal("99", provSearch.Items[0].ProvinceCode);

            // District + partial patch
            var crDist = await w2.CreateDistrictAsync(new DistrictInput { DistrictCode = "991", ProvinceCode = "99", DistrictName = "Huyện A" });
            Assert.True(crDist.ok, crDist.msg);
            var updDist = await w2.UpdateDistrictAsync("991", new DistrictPatchInput { DistrictName = "Huyện A Mới" });
            Assert.True(updDist.ok);
            Assert.Equal("99", updDist.data!.ProvinceCode);

            // Ward + partial patch
            var crWard = await w2.CreateWardAsync(new WardInput { WardCode = "99101", ProvinceCode = "99", DistrictCode = "991", WardName = "Xã X", NetworkID = "NET99" });
            Assert.True(crWard.ok, crWard.msg);
            var updWard = await w2.UpdateWardAsync("99101", new WardPatchInput { WardName = "Xã X Mới" });
            Assert.True(updWard.ok);
            Assert.Equal("NET99", updWard.data!.NetworkID);
            Assert.Equal("991", updWard.data.DistrictCode);

            // ContractType (LoadMst_ContractType)
            var crCt = await w2.CreateContractTypeAsync(new ContractTypeW2Input { ContractType = "ND", ContractTypeName = "Hợp đồng nguyên tắc", Description = "Mô tả giữ nguyên" });
            Assert.True(crCt.ok, crCt.msg);
            var updCt = await w2.UpdateContractTypeAsync("ND", new ContractTypeW2PatchInput { ContractTypeName = "HĐ nguyên tắc v2" });
            Assert.True(updCt.ok);
            Assert.Equal("Mô tả giữ nguyên", updCt.data!.Description);

            Assert.True((await w2.DeleteWardAsync("99101")).ok);
            Assert.True((await w2.DeleteDistrictAsync("991")).ok);
            Assert.True((await w2.DeleteProvinceAsync("99")).ok);
            Assert.True((await w2.DeleteContractTypeAsync("ND")).ok);
        }
    }

    [Fact]
    public async Task Wave2_CustomerLookups_Hierarchy_And_GovIdType()
    {
        var (_, _, w2, conn) = await NewEnvAsync();
        using (conn)
        {
            // Area hierarchy
            var crArea = await w2.CreateAreaAsync(new AreaInput
            {
                AreaCode = "KV-HP",
                AreaName = "Hải Phòng",
                AreaCodeParent = "KV-MB",
                AreaDesc = "Cảng Hải Phòng"
            });
            Assert.True(crArea.ok, crArea.msg);
            Assert.Equal(1, crArea.data!.AreaLevel);
            Assert.Equal("KV-MB/KV-HP", crArea.data.AreaBUPattern);

            var patchArea = await w2.UpdateAreaAsync("KV-HP", new AreaPatchInput { AreaName = "TP Hải Phòng" });
            Assert.True(patchArea.ok);
            Assert.Equal("Cảng Hải Phòng", patchArea.data!.AreaDesc);

            // CustomerGroup hierarchy
            var crCg = await w2.CreateCustomerGroupAsync(new CustomerGroupW2Input
            {
                CustomerGrpCode = "KH-VIP-2",
                CustomerGrpName = "VIP Cấp 2",
                CustomerGrpCodeParent = "KH-DN-VIP",
                CustomerGrpDesc = "Desc giữ nguyên"
            });
            Assert.True(crCg.ok, crCg.msg);
            Assert.Equal(2, crCg.data!.CustomerGrpLevel);

            // CustomerSource hierarchy
            var crCs = await w2.CreateCustomerSourceAsync(new CustomerSourceW2Input
            {
                CustomerSourceCode = "WEB-SEO",
                CustomerSourceName = "SEO Tự nhiên",
                CustomerSourceCodeParent = "WEB",
                CustomerSourceDesc = "Organic traffic"
            });
            Assert.True(crCs.ok, crCs.msg);
            Assert.Equal(1, crCs.data!.CustomerSourceLevel);

            // GovIDType
            var crGov = await w2.CreateGovIdTypeAsync(new GovIdTypeInput { GovIDType = "GPKD", GovIDTypeName = "Giấy phép kinh doanh", Remark = "Ghi chú gốc" });
            Assert.True(crGov.ok, crGov.msg);
            var updGov = await w2.UpdateGovIdTypeAsync("GPKD", new GovIdTypePatchInput { GovIDTypeName = "GPKD Doanh nghiệp" });
            Assert.True(updGov.ok);
            Assert.Equal("Ghi chú gốc", updGov.data!.Remark);

            // LoadMst_Customer lookup
            var custs = await w2.SearchCustomersLookupAsync(null, null, true, 0, 20);
            Assert.True(custs.TotalCount > 0);
        }
    }

    [Fact]
    public async Task Wave2_SysAccessShowDetail_SysGroupUsers_And_NotifyMatrix()
    {
        var (_, _, w2, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Sys_Access / ShowDetailData
            var saveGrps = await w2.SaveGroupsForObjectAsync("MENU_QL_CAU_HINH_HIEN_THI_SO_THAP_PHAN", ["GRP_ADMIN", "GRP_SIGNER"], "test");
            Assert.True(saveGrps.ok, saveGrps.msg);
            var detailVm = await w2.GetSysAccessDetailDataAsync("MENU_QL_CAU_HINH_HIEN_THI_SO_THAP_PHAN");
            Assert.Contains("GRP_ADMIN", detailVm.AssignedGroupCodes);
            Assert.Contains("GRP_SIGNER", detailVm.AssignedGroupCodes);

            // 2. Sys_Group / GetSysUser
            var usersVm = await w2.GetSysGroupUsersAsync("GRP_SIGNER");
            Assert.NotEmpty(usersVm.AllUsers);
            var firstTwo = usersVm.AllUsers.Take(2).Select(u => u.UserCode).ToList();
            var saveUsers = await w2.SaveUserInGroupAsync("GRP_SIGNER", firstTwo, "0100112233", "test");
            Assert.True(saveUsers.ok, saveUsers.msg);
            Assert.Equal(firstTwo.Count, saveUsers.data.Count);

            // 3. Map_UserInNotifyType
            var upNt = await w2.UpsertNotifyTypeAsync(new NotifyTypeInput { NotifyType = "CONTRACT_SIGN_OK", NotifyDesc = "Hoàn tất ký HĐ", DefaultActive = true });
            Assert.True(upNt.ok, upNt.msg);

            var saveMatrix = await w2.SaveNotifyMatrixAsync([
                new NotifyMapCellInput { UserCode = "ketoan@qcontract.vn", NotifyType = "CONTRACT_SIGN_OK", FlagNotify = "1" }
            ], "test");
            Assert.True(saveMatrix.ok);

            var matrix = await w2.GetNotifyMatrixAsync("ketoan", null);
            Assert.Single(matrix.Users);
            Assert.Contains(matrix.Mappings, m => m.UserCode == "ketoan@qcontract.vn" && m.NotifyType == "CONTRACT_SIGN_OK" && m.FlagNotify == "1");
        }
    }
}
