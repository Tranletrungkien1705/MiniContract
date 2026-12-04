using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Turbo-B Wave 1 (10 màn: Mst_Channel Email/SMS/Zalo, Mst_ColumnConfigGroup,
/// Mst_FinishedContractReason, Mst_SubmissionForm + DetailOtherTemplate + DetailZNSTemplate,
/// Sys_Access/GetFunction, Sys_Group/GetSysObject).
/// </summary>
public class TurboBWave1Tests
{
    private static async Task<(AppDbContext db, TurboBService svc, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), conn);
    }

    [Fact]
    public async Task Channels_PartialSave_Validation_And_ZaloConnect()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var initial = await svc.GetChannelBundleAsync();
            Assert.Equal("EMAIL", initial.Channel.ChannelTypeContract);
            Assert.Equal("noreply@qcontract.vn", initial.Email.MailFrom);
            Assert.Equal("QCONTRACT", initial.Sms.SMSBrandName);
            Assert.True(initial.Zalo.FlagIsConnect);

            // Partial save chỉ đổi ChannelTypeOTP = SMS -> giữ nguyên MailFrom, SMSBrandName, SubFormCodeEmailContract
            var (okPartial, msgPartial, afterPartial) = await svc.SaveChannelsAsync(new ChannelSaveInput
            {
                ChannelTypeOTP = "SMS",
                SubFormCodeSMSOTP = "SUB-SMS-OTP"
            }, partial: true, validateSelectedForms: true);
            Assert.True(okPartial, msgPartial);
            Assert.Equal("SMS", afterPartial.Channel.ChannelTypeOTP);
            Assert.Equal("noreply@qcontract.vn", afterPartial.Email.MailFrom);
            Assert.Equal("SUB-EMAIL-HD", afterPartial.Email.SubFormCodeEmailContract);
            Assert.Equal("QCONTRACT", afterPartial.Sms.SMSBrandName);

            // Case âm: chọn ZALO làm kênh mặc định nhưng xóa sạch mẫu Zalo khi validate=true -> fail
            var (okBad, _, _) = await svc.SaveChannelsAsync(new ChannelSaveInput
            {
                ChannelTypeContract = "ZALO",
                SubFormCodeContractPhone = "",
                SubFormCodeContractZaloUserId = ""
            }, partial: false, validateSelectedForms: true);
            Assert.False(okBad);

            // Ngắt kết nối & kết nối lại Zalo OA
            var (okDisc, _) = await svc.DisconnectZaloOaAsync("test");
            Assert.True(okDisc);
            var afterDisc = await svc.GetChannelBundleAsync();
            Assert.False(afterDisc.Zalo.FlagIsConnect);

            var (okConn, _, za) = await svc.ConnectZaloOaAsync(new ZaloConnectInput { ZaloOAID = "999888", OAName = "OA Test" });
            Assert.True(okConn);
            Assert.True(za.FlagIsConnect);
            Assert.Equal("999888", za.ZaloOAID);
        }
    }

    [Fact]
    public async Task ColumnConfigGroup_Crud_PartialPatch_And_ExactLikeSearch()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: trùng mã seed QTY
            var dup = await svc.CreateColumnConfigGroupAsync(new ColumnConfigGroupInput
            {
                ColumnConfigGrpCode = "qty",
                ColumnGrpName = "Trùng mã",
                ColumnGrpFormat = 2
            });
            Assert.False(dup.ok);

            // Case âm: số thập phân ngoài [0..10]
            var badFmt = await svc.CreateColumnConfigGroupAsync(new ColumnConfigGroupInput
            {
                ColumnConfigGrpCode = "BAD",
                ColumnGrpName = "Lỗi format",
                ColumnGrpFormat = 99
            });
            Assert.False(badFmt.ok);

            // Tạo 2 bản ghi kiểm tra escape "_" trong LIKE
            var c1 = await svc.CreateColumnConfigGroupAsync(new ColumnConfigGroupInput
            {
                ColumnConfigGrpCode = "COL_A",
                ColumnGrpName = "Nhóm có gạch dưới",
                ColumnGrpFormat = 3,
                ColumnGrpDesc = "Mô tả gốc"
            });
            var c2 = await svc.CreateColumnConfigGroupAsync(new ColumnConfigGroupInput
            {
                ColumnConfigGrpCode = "COLXA",
                ColumnGrpName = "Nhóm không gạch dưới",
                ColumnGrpFormat = 4
            });
            Assert.True(c1.ok);
            Assert.True(c2.ok);

            // Tìm "COL_" chỉ khớp COL_A, không khớp COLXA
            var found = await svc.SearchColumnConfigGroupsAsync("COL_", 0, 10);
            Assert.Single(found.Items);
            Assert.Equal("COL_A", found.Items[0].ColumnConfigGrpCode);

            // Partial patch chỉ sửa ColumnGrpName -> giữ ColumnGrpFormat=3 & ColumnGrpDesc="Mô tả gốc"
            var patched = await svc.UpdateColumnConfigGroupAsync("COL_A", new ColumnConfigGroupPatchInput
            {
                ColumnGrpName = "Nhóm đã sửa tên"
            });
            Assert.True(patched.ok);
            Assert.Equal("Nhóm đã sửa tên", patched.data!.ColumnGrpName);
            Assert.Equal(3, patched.data.ColumnGrpFormat);
            Assert.Equal("Mô tả gốc", patched.data.ColumnGrpDesc);

            Assert.True((await svc.DeleteColumnConfigGroupAsync("COLXA")).ok);
            Assert.Null(await svc.GetColumnConfigGroupAsync("COLXA"));
        }
    }

    [Fact]
    public async Task FinishedContractReason_Crud_PartialPatch_InUseGuard_And_CsvImport()
    {
        var (db, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            var cr = await svc.CreateFinishedReasonAsync(new FinishedReasonInput
            {
                ContractFinishReasonCode = "F90",
                ContractFinishReasonName = "Thay đổi phạm vi",
                FinishType = "STOPPED",
                FinishDescription = "Diễn giải giữ nguyên"
            });
            Assert.True(cr.ok, cr.msg);

            // Case âm: FinishType ngoài FINISHED/STOPPED bị chặn bởi Mst_FinishedContractReason_Invalid_FinishType
            var badType = await svc.CreateFinishedReasonAsync(new FinishedReasonInput
            {
                ContractFinishReasonCode = "F_BAD",
                ContractFinishReasonName = "Loại sai",
                FinishType = "NORMAL"
            });
            Assert.False(badType.ok);
            Assert.Contains("Mst_FinishedContractReason_Invalid_FinishType", badType.msg);

            // Partial patch chỉ đổi ContractFinishReasonName -> giữ nguyên FinishType & FinishDescription
            var upd = await svc.UpdateFinishedReasonAsync("F90", new FinishedReasonPatchInput
            {
                ContractFinishReasonName = "Thay đổi phạm vi (mới)"
            });
            Assert.True(upd.ok);
            Assert.Equal("STOPPED", upd.data!.FinishType);
            Assert.Equal("Diễn giải giữ nguyên", upd.data.FinishDescription);

            // Gán lý do F90 cho 1 hợp đồng -> không cho phép xóa
            var contract = await db.Contracts.FirstAsync();
            contract.ContractFinishReasonCode = "F90";
            await db.SaveChangesAsync();

            var delInUse = await svc.DeleteFinishedReasonAsync("F90");
            Assert.False(delInUse.ok);

            // Import CSV
            var csv = "ContractFinishReasonCode,ContractFinishReasonName,FinishType,FinishDescription,FlagActive\nF91,Lý do CSV 1,FINISHED,Desc 1,1\nF90,Trùng,FINISHED,Skip,1\n";
            var imp = await svc.ImportFinishedReasonsCsvAsync(csv, "test");
            Assert.True(imp.ok);
            Assert.Equal(1, imp.imported);
            Assert.Equal(1, imp.skipped);
        }
    }

    [Fact]
    public async Task SubmissionForm_OtherAndZns_Crud_PartialPatch_Copy_And_InUseGuard()
    {
        var (_, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            // Tạo mới mẫu Email (DetailOtherTemplate)
            var crEmail = await svc.CreateSubmissionFormAsync(new SubmissionFormUpsertInput
            {
                SubFormCode = "SUB-TEST-MAIL",
                SubFormName = "Mẫu Test Email",
                ChannelType = "EMAIL",
                BulletinType = "CONTRACT",
                SubTitle = "Tiêu đề gốc",
                Message = "<p>Xin chào ${CustomerName}</p>"
            });
            Assert.True(crEmail.ok, crEmail.msg);

            // Partial patch chỉ đổi SubFormName -> giữ nguyên SubTitle & Message
            var patchEmail = await svc.PatchSubmissionFormAsync("SUB-TEST-MAIL", new SubmissionFormPatchInput
            {
                SubFormName = "Mẫu Test Email v2"
            });
            Assert.True(patchEmail.ok);
            var dtlEmail = await svc.GetSubmissionFormDetailAsync("SUB-TEST-MAIL");
            Assert.Equal("Mẫu Test Email v2", dtlEmail!.Form.SubFormName);
            Assert.Equal("Tiêu đề gốc", dtlEmail.Message.SubTitle);
            Assert.Equal("<p>Xin chào ${CustomerName}</p>", dtlEmail.Message.Message);

            // Tạo mới mẫu Zalo ZNS (DetailZNSTemplate)
            var crZns = await svc.CreateSubmissionFormAsync(new SubmissionFormUpsertInput
            {
                SubFormCode = "SUB-TEST-ZNS",
                SubFormName = "Mẫu Test ZNS",
                ChannelType = "ZALO",
                BulletinType = "OTP",
                IDZNS = "ZNS-OTP-001",
                ZnsParams =
                [
                    new SubmissionFormZnsItemInput { ParamContractCodeZNS = "otp", SourceDataType = "SYS", ParamContractCode = "OTPCODE" }
                ]
            });
            Assert.True(crZns.ok, crZns.msg);
            var dtlZns = await svc.GetSubmissionFormDetailAsync("SUB-TEST-ZNS");
            Assert.NotNull(dtlZns!.ZnsTemplateDtl);
            Assert.Single(dtlZns.ZnsParams);
            Assert.Equal("OTPCODE", dtlZns.ZnsParams[0].ParamContractCode);

            // Nhân bản mẫu Email
            var copied = await svc.CopySubmissionFormAsync("SUB-TEST-MAIL", "SUB-TEST-COPY", "Bản sao");
            Assert.True(copied.ok, copied.msg);
            var dtlCopy = await svc.GetSubmissionFormDetailAsync("SUB-TEST-COPY");
            Assert.Equal("Tiêu đề gốc", dtlCopy!.Message.SubTitle);

            // Không thể xóa mẫu đang được dùng bởi Mst_Channel ("SUB-EMAIL-HD")
            var delInUse = await svc.DeleteSubmissionFormAsync("SUB-EMAIL-HD");
            Assert.False(delInUse.ok);

            // Xóa mẫu mới tạo thành công
            Assert.True((await svc.DeleteSubmissionFormAsync("SUB-TEST-COPY")).ok);
        }
    }

    [Fact]
    public async Task SysAccess_GetFunction_And_SysGroup_GetSysObject_RoundTrip()
    {
        var (db, svc, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Sys_Access / GetFunction: gán thêm FUNC cho MENU_QL_MAU_ND_GUI
            var saveFuncs = await svc.SaveMenuFunctionsAsync("MENU_QL_MAU_ND_GUI",
                ["BTN_SUBMISSION_FORM_SAVE", "BTN_CONTRACT_CREATE"], "test");
            Assert.True(saveFuncs.ok);
            Assert.Equal(2, saveFuncs.assignedCount);

            var menuVm = await svc.GetMenuFunctionAssignmentAsync("MENU_QL_MAU_ND_GUI");
            Assert.Contains("BTN_CONTRACT_CREATE", menuVm.SelectedFunctionCodes);

            // 2. Sys_Group / GetSysObject: tạo nhóm mới + partial update + gán Menu -> tự resolve FUNC của Menu
            var crGrp = await svc.CreateSysGroupAsync(new SysGroupInput
            {
                GroupCode = "GRP_AUDIT",
                GroupName = "Nhóm kiểm toán",
                MST = "0100112233"
            });
            Assert.True(crGrp.ok, crGrp.msg);

            var updGrp = await svc.UpdateSysGroupAsync("GRP_AUDIT", new SysGroupPatchInput
            {
                GroupName = "Nhóm kiểm toán nội bộ"
            });
            Assert.True(updGrp.ok);
            Assert.Equal("0100112233", updGrp.data!.MST);

            var saveObjs = await svc.SaveGroupObjectsAsync("GRP_AUDIT",
                ["MENU_QL_MAU_ND_GUI", "BTN_QL_NHOM_ND_GAN_MENU_BUTTON_VAO_NHOM"], "test");
            Assert.True(saveObjs.ok);

            // ResolveObjects phải tự gán kèm BTN_SUBMISSION_FORM_SAVE & BTN_CONTRACT_CREATE thuộc MENU_QL_MAU_ND_GUI
            var grpObjs = await svc.GetGroupObjectsAssignmentAsync("GRP_AUDIT");
            var codes = grpObjs.AssignedAccesses.Select(a => a.ObjectCode).ToHashSet();
            Assert.Contains("MENU_QL_MAU_ND_GUI", codes);
            Assert.Contains("BTN_SUBMISSION_FORM_SAVE", codes);
            Assert.Contains("BTN_CONTRACT_CREATE", codes);
            Assert.Contains("BTN_QL_NHOM_ND_GAN_MENU_BUTTON_VAO_NHOM", codes);

            // Đảm bảo SysAccesses lưu trong DB
            Assert.Equal(4, await db.SysAccesses.CountAsync(x => x.GroupCode == "GRP_AUDIT"));
        }
    }
}
