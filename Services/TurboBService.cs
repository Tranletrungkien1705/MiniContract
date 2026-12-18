using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

// ═══════════════════════════════════════════════════════════════════════
// DTOs & ViewModels cho Turbo-B Wave 1
// ═══════════════════════════════════════════════════════════════════════

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public class ChannelBundleVm
{
    public ChannelConfig Channel { get; set; } = new();
    public ChannelEmailConfig Email { get; set; } = new();
    public ChannelSmsConfig Sms { get; set; } = new();
    public ChannelZaloConfig Zalo { get; set; } = new();
    public List<SubmissionForm> EmailContractForms { get; set; } = [];
    public List<SubmissionForm> EmailOtpForms { get; set; } = [];
    public List<SubmissionForm> SmsContractForms { get; set; } = [];
    public List<SubmissionForm> SmsOtpForms { get; set; } = [];
    public List<SubmissionForm> ZaloUserIdContractForms { get; set; } = [];
    public List<SubmissionForm> ZaloZnsContractForms { get; set; } = [];
    public List<SubmissionForm> ZaloZnsOtpForms { get; set; } = [];
}

public class ChannelSaveInput
{
    public string? ChannelTypeContract { get; set; }
    public string? ChannelTypeOTP { get; set; }
    public string? ChannelTypeAccessKey { get; set; }
    public bool? FlagActive { get; set; }

    // Email
    public string? SubFormCodeEmailContract { get; set; }
    public string? SubFormCodeEmailOTP { get; set; }
    public string? SubFormCodeEmailAccessKey { get; set; }
    public string? MailFrom { get; set; }
    public string? DisplayNameMailFrom { get; set; }
    public string? APIsSendMail { get; set; }
    public string? ApiKeySendMail { get; set; }
    public string? SolutionCodeSendMail { get; set; }

    // SMS
    public string? SubFormCodeContractSMS { get; set; }
    public string? SubFormCodeSMSOTP { get; set; }
    public string? SubFormCodeSMSAccessKey { get; set; }
    public string? SMSBrandName { get; set; }

    // Zalo
    public string? SubFormCodeContractZaloUserId { get; set; }
    public string? SubFormCodeContractPhone { get; set; }
    public string? SubFormCodeOTP { get; set; }
    public string? SubFormCodeAccessKeyZaloUserId { get; set; }
    public string? SubFormCodeAccessKeyPhone { get; set; }
    public string? AppID { get; set; }
    public string? ZaloOAID { get; set; }
    public bool? FlagIsCustomApp { get; set; }
    public bool? FlagIsConnect { get; set; }
    public string? AccessCode { get; set; }
    public string? AppSecret { get; set; }
    public string? AccessCodeVerify { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? moa_OAID { get; set; }
    public string? moa_OAName { get; set; }
    public string? moa_OAAvatar { get; set; }

    public string? Actor { get; set; }
}

public class ZaloConnectInput
{
    public string? AppID { get; set; }
    public string? ZaloOAID { get; set; }
    public string? OAName { get; set; }
    public string? OAAvatar { get; set; }
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? Actor { get; set; }
}

public class ColumnConfigGroupInput
{
    public string ColumnConfigGrpCode { get; set; } = "";
    public string ColumnGrpName { get; set; } = "";
    public int ColumnGrpFormat { get; set; }
    public string? ColumnGrpDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class ColumnConfigGroupPatchInput
{
    public string? ColumnGrpName { get; set; }
    public int? ColumnGrpFormat { get; set; }
    public string? ColumnGrpDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class FinishedReasonInput
{
    public string ContractFinishReasonCode { get; set; } = "";
    public string ContractFinishReasonName { get; set; } = "";
    public string? FinishType { get; set; }
    public string? FinishDescription { get; set; }
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class FinishedReasonPatchInput
{
    public string? ContractFinishReasonName { get; set; }
    public string? FinishType { get; set; }
    public string? FinishDescription { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class SubmissionFormFilter
{
    public string? Keyword { get; set; }
    public string? CheckedChannelType { get; set; }
    public string? CheckedBulletinType { get; set; }
    public string? CheckedStatusUse { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; } = 10;
}

public class ZaloParamSpecDto
{
    public string Name { get; set; } = "";
    public bool Require { get; set; } = true;
    public string Type { get; set; } = "STRING";
    public int MaxLength { get; set; } = 100;
}

public class ZaloTemplateDtlVm
{
    public string TemplateId { get; set; } = "";
    public string TemplateName { get; set; } = "";
    public string Status { get; set; } = "ENABLE";
    public string PreviewUrl { get; set; } = "";
    public List<ZaloParamSpecDto> ListParams { get; set; } = [];
}

public class SubmissionFormDetailVm
{
    public SubmissionForm Form { get; set; } = new();
    public SubmissionFormMessage Message { get; set; } = new();
    public List<SubmissionFormZns> ZnsParams { get; set; } = [];
    public List<ParamContractSubmissForm> SystemParams { get; set; } = [];
    public ZaloTemplateDtlVm? ZnsTemplateDtl { get; set; }
    public List<string> AvailableChannels { get; set; } = ["EMAIL", "SMS", "ZALO"];
    public bool IsCreate { get; set; }
}

public class SubmissionFormZnsItemInput
{
    public string ParamContractCodeZNS { get; set; } = "";
    public string? SourceDataType { get; set; }
    public string? ParamContractCode { get; set; }
    public string? ParamValue { get; set; }
    public string? ParamContractName { get; set; }
    public string? ParamContractType { get; set; }
}

public class SubmissionFormUpsertInput
{
    public string SubFormCode { get; set; } = "";
    public string SubFormName { get; set; } = "";
    public string ChannelType { get; set; } = "EMAIL";
    public string BulletinType { get; set; } = "CONTRACT";
    public string? IDZNS { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? SubTitle { get; set; }
    public string? Message { get; set; }
    public List<SubmissionFormZnsItemInput>? ZnsParams { get; set; }
    public string? Actor { get; set; }
}

public class SubmissionFormPatchInput
{
    public string? SubFormName { get; set; }
    public string? ChannelType { get; set; }
    public string? BulletinType { get; set; }
    public string? IDZNS { get; set; }
    public bool? FlagActive { get; set; }
    public string? SubTitle { get; set; }
    public string? Message { get; set; }
    public List<SubmissionFormZnsItemInput>? ZnsParams { get; set; }
    public string? Actor { get; set; }
}

public class MenuFunctionsVm
{
    public string MenuObjectCode { get; set; } = "";
    public string? MenuObjectName { get; set; }
    public List<SysObject> AllFunctions { get; set; } = [];
    public List<string> SelectedFunctionCodes { get; set; } = [];
}

public class SysGroupInput
{
    public string GroupCode { get; set; } = "";
    public string GroupName { get; set; } = "";
    public string? MST { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class SysGroupPatchInput
{
    public string? GroupName { get; set; }
    public string? MST { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class GroupObjectsVm
{
    public string GroupCode { get; set; } = "";
    public string? GroupName { get; set; }
    public List<SysObject> AllObjects { get; set; } = [];
    public List<SysAccess> AssignedAccesses { get; set; } = [];
}

// ═══════════════════════════════════════════════════════════════════════
// Interface & Service
// ═══════════════════════════════════════════════════════════════════════

public interface ITurboBService
{
    // 1-3: Mst_Channel (Email, SMS, Zalo)
    Task<ChannelBundleVm> GetChannelBundleAsync();
    Task<(bool ok, string msg, ChannelBundleVm data)> SaveChannelsAsync(ChannelSaveInput input, bool partial = true, bool validateSelectedForms = false, string? scope = null);
    Task<(bool ok, string msg, ChannelZaloConfig data)> ConnectZaloOaAsync(ZaloConnectInput input);
    Task<(bool ok, string msg)> DisconnectZaloOaAsync(string actor = "web");

    // 4: Mst_ColumnConfigGroup
    Task<PagedResult<ColumnConfigGroup>> SearchColumnConfigGroupsAsync(string? keyword, int page = 0, int pageSize = 10);
    Task<ColumnConfigGroup?> GetColumnConfigGroupAsync(string code);
    Task<(bool ok, string msg, ColumnConfigGroup? data)> CreateColumnConfigGroupAsync(ColumnConfigGroupInput input);
    Task<(bool ok, string msg, ColumnConfigGroup? data)> UpdateColumnConfigGroupAsync(string code, ColumnConfigGroupPatchInput input);
    Task<(bool ok, string msg)> DeleteColumnConfigGroupAsync(string code);

    // 5: Mst_FinishedContractReason
    Task<PagedResult<FinishedContractReason>> SearchFinishedReasonsAsync(string? keyword, string? flagActive, int page = 0, int pageSize = 10);
    Task<FinishedContractReason?> GetFinishedReasonAsync(string code);
    Task<(bool ok, string msg, FinishedContractReason? data)> CreateFinishedReasonAsync(FinishedReasonInput input);
    Task<(bool ok, string msg, FinishedContractReason? data)> UpdateFinishedReasonAsync(string code, FinishedReasonPatchInput input);
    Task<(bool ok, string msg)> DeleteFinishedReasonAsync(string code);
    Task<(bool ok, string msg, int imported, int skipped)> ImportFinishedReasonsCsvAsync(string csvContent, string actor = "web");

    // 6-8: Mst_SubmissionForm + DetailOtherTemplate + DetailZNSTemplate
    Task<PagedResult<SubmissionForm>> SearchSubmissionFormsAsync(SubmissionFormFilter filter);
    Task<SubmissionFormDetailVm?> GetSubmissionFormDetailAsync(string subFormCode);
    Task<SubmissionFormDetailVm> GetNewSubmissionFormModelAsync();
    Task<List<ParamContractSubmissForm>> GetParamContractSubmissFormsAsync();
    Task<ZaloTemplateDtlVm> GetZnsTemplateDtlAsync(string idZns, string? subFormCode = null);
    Task<(bool ok, string msg, SubmissionForm? data)> CreateSubmissionFormAsync(SubmissionFormUpsertInput input);
    Task<(bool ok, string msg, SubmissionForm? data)> PatchSubmissionFormAsync(string subFormCode, SubmissionFormPatchInput input);
    Task<(bool ok, string msg, SubmissionForm? data)> CopySubmissionFormAsync(string sourceCode, string newCode, string? newName, string actor = "web");
    Task<(bool ok, string msg)> DeleteSubmissionFormAsync(string subFormCode);

    // 9: Sys_Access / GetFunction
    Task<(List<SysObject> Menus, List<SysAccess> Accesses)> GetSysAccessIndexAsync(string? keyword = null, string? selectedMenuCode = null);
    Task<List<SysAccess>> GetMenuAccessDetailsAsync(string menuObjectCode);
    Task<MenuFunctionsVm> GetMenuFunctionAssignmentAsync(string menuObjectCode);
    Task<(bool ok, string msg, int assignedCount)> SaveMenuFunctionsAsync(string menuObjectCode, List<string> functionCodes, string actor = "web");

    // 10: Sys_Group / GetSysObject
    Task<PagedResult<SysGroup>> SearchSysGroupsAsync(string? groupName, int page = 0, int pageSize = 10);
    Task<SysGroup?> GetSysGroupAsync(string groupCode);
    Task<(bool ok, string msg, SysGroup? data)> CreateSysGroupAsync(SysGroupInput input);
    Task<(bool ok, string msg, SysGroup? data)> UpdateSysGroupAsync(string groupCode, SysGroupPatchInput input);
    Task<(bool ok, string msg)> DeleteSysGroupAsync(string groupCode);
    Task<GroupObjectsVm> GetGroupObjectsAssignmentAsync(string groupCode);
    Task<(bool ok, string msg, int assignedCount)> SaveGroupObjectsAsync(string groupCode, List<string> objectCodes, string actor = "web");
}

public class TurboBService(AppDbContext db) : ITurboBService
{
    private static readonly HashSet<string> ValidChannelTypes = new(StringComparer.OrdinalIgnoreCase) { "EMAIL", "SMS", "ZALO" };
    private static readonly HashSet<string> ValidBulletinTypes = new(StringComparer.OrdinalIgnoreCase) { "CONTRACT", "OTP" };
    private static readonly HashSet<string> ValidFinishTypes = new(StringComparer.OrdinalIgnoreCase) { "FINISHED", "STOPPED" };

    private static string EscapeLike(string raw)
        => raw.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string NormCode(string? code) => (code ?? "").Trim().ToUpperInvariant();

    // ── 1-3: Mst_Channel ────────────────────────────────────────────────

    public async Task<ChannelBundleVm> GetChannelBundleAsync()
    {
        var ch = await db.ChannelConfigs.AsNoTracking().FirstOrDefaultAsync() ?? new ChannelConfig();
        var em = await db.ChannelEmailConfigs.AsNoTracking().FirstOrDefaultAsync() ?? new ChannelEmailConfig();
        var sm = await db.ChannelSmsConfigs.AsNoTracking().FirstOrDefaultAsync() ?? new ChannelSmsConfig();
        var za = await db.ChannelZaloConfigs.AsNoTracking().FirstOrDefaultAsync() ?? new ChannelZaloConfig();
        var forms = await db.SubmissionForms.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.SubFormCode).ToListAsync();

        return new ChannelBundleVm
        {
            Channel = ch,
            Email = em,
            Sms = sm,
            Zalo = za,
            EmailContractForms = forms.Where(x => x.BulletinType == "CONTRACT" && x.ChannelType == "EMAIL" && string.IsNullOrEmpty(x.IDZNS)).ToList(),
            EmailOtpForms = forms.Where(x => x.BulletinType == "OTP" && x.ChannelType == "EMAIL" && string.IsNullOrEmpty(x.IDZNS)).ToList(),
            SmsContractForms = forms.Where(x => x.BulletinType == "CONTRACT" && x.ChannelType == "SMS" && string.IsNullOrEmpty(x.IDZNS)).ToList(),
            SmsOtpForms = forms.Where(x => x.BulletinType == "OTP" && x.ChannelType == "SMS" && string.IsNullOrEmpty(x.IDZNS)).ToList(),
            ZaloUserIdContractForms = forms.Where(x => x.BulletinType == "CONTRACT" && x.ChannelType == "ZALO" && string.IsNullOrEmpty(x.IDZNS)).ToList(),
            ZaloZnsContractForms = forms.Where(x => x.BulletinType == "CONTRACT" && x.ChannelType == "ZALO" && !string.IsNullOrEmpty(x.IDZNS)).ToList(),
            ZaloZnsOtpForms = forms.Where(x => x.BulletinType == "OTP" && x.ChannelType == "ZALO" && !string.IsNullOrEmpty(x.IDZNS)).ToList(),
        };
    }

    public async Task<(bool ok, string msg, ChannelBundleVm data)> SaveChannelsAsync(
        ChannelSaveInput input, bool partial = true, bool validateSelectedForms = false, string? scope = null)
    {
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        var ch = await db.ChannelConfigs.FirstOrDefaultAsync();
        if (ch == null) { ch = new ChannelConfig(); db.ChannelConfigs.Add(ch); }

        var em = await db.ChannelEmailConfigs.FirstOrDefaultAsync();
        if (em == null) { em = new ChannelEmailConfig(); db.ChannelEmailConfigs.Add(em); }

        var sm = await db.ChannelSmsConfigs.FirstOrDefaultAsync();
        if (sm == null) { sm = new ChannelSmsConfig(); db.ChannelSmsConfigs.Add(sm); }

        var za = await db.ChannelZaloConfigs.FirstOrDefaultAsync();
        if (za == null) { za = new ChannelZaloConfig(); db.ChannelZaloConfigs.Add(za); }

        if (input.ChannelTypeContract != null)
        {
            var v = NormCode(input.ChannelTypeContract);
            if (!string.IsNullOrEmpty(v) && !ValidChannelTypes.Contains(v))
                return (false, $"Kênh gửi HĐ mặc định '{input.ChannelTypeContract}' không hợp lệ (EMAIL/SMS/ZALO).", await GetChannelBundleAsync());
            ch.ChannelTypeContract = v;
        }
        if (input.ChannelTypeOTP != null)
        {
            var v = NormCode(input.ChannelTypeOTP);
            if (!string.IsNullOrEmpty(v) && !ValidChannelTypes.Contains(v))
                return (false, $"Kênh gửi OTP mặc định '{input.ChannelTypeOTP}' không hợp lệ (EMAIL/SMS/ZALO).", await GetChannelBundleAsync());
            ch.ChannelTypeOTP = v;
        }
        if (input.ChannelTypeAccessKey != null)
        {
            var v = NormCode(input.ChannelTypeAccessKey);
            if (!string.IsNullOrEmpty(v) && !ValidChannelTypes.Contains(v))
                return (false, $"Kênh gửi AccessKey mặc định '{input.ChannelTypeAccessKey}' không hợp lệ (EMAIL/SMS/ZALO).", await GetChannelBundleAsync());
            ch.ChannelTypeAccessKey = v;
        }
        if (input.FlagActive.HasValue) ch.FlagActive = input.FlagActive.Value;
        ch.LogLUDTimeUTC = now;
        ch.LogLUBy = actor;

        // Validate mọi SubFormCode* khác rỗng đều phải tồn tại và Active
        var subFormChecks = new (string Label, string? Code)[]
        {
            ("SubFormCodeEmailContract", input.SubFormCodeEmailContract),
            ("SubFormCodeEmailOTP", input.SubFormCodeEmailOTP),
            ("SubFormCodeEmailAccessKey", input.SubFormCodeEmailAccessKey),
            ("SubFormCodeContractSMS", input.SubFormCodeContractSMS),
            ("SubFormCodeSMSOTP", input.SubFormCodeSMSOTP),
            ("SubFormCodeSMSAccessKey", input.SubFormCodeSMSAccessKey),
            ("SubFormCodeContractZaloUserId", input.SubFormCodeContractZaloUserId),
            ("SubFormCodeContractPhone", input.SubFormCodeContractPhone),
            ("SubFormCodeOTP", input.SubFormCodeOTP),
            ("SubFormCodeAccessKeyZaloUserId", input.SubFormCodeAccessKeyZaloUserId),
            ("SubFormCodeAccessKeyPhone", input.SubFormCodeAccessKeyPhone),
        };
        var nonEmptyCodes = subFormChecks
            .Where(x => !string.IsNullOrWhiteSpace(x.Code))
            .Select(x => NormCode(x.Code))
            .Distinct()
            .ToList();
        if (nonEmptyCodes.Count > 0)
        {
            var activeForms = await db.SubmissionForms
                .Where(x => nonEmptyCodes.Contains(x.SubFormCode) && x.FlagActive)
                .Select(x => x.SubFormCode)
                .ToListAsync();
            var activeSet = activeForms.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (label, rawCode) in subFormChecks)
            {
                if (string.IsNullOrWhiteSpace(rawCode)) continue;
                var norm = NormCode(rawCode);
                if (!activeSet.Contains(norm))
                    return (false, $"Mẫu gửi '{rawCode.Trim()}' ({label}) không tồn tại hoặc đang ngừng hoạt động!", await GetChannelBundleAsync());
            }
        }

        var normScope = string.IsNullOrWhiteSpace(scope) ? null : scope.Trim().ToUpperInvariant();
        bool saveEmail = normScope == null || normScope == "EMAIL";
        bool saveSms = normScope == null || normScope == "SMS";
        bool saveZalo = normScope == null || normScope == "ZALO";

        // Email (partial-safe & scope-safe: lưu standalone Email không wipe SMS/Zalo)
        if (saveEmail)
        {
            if (!partial || normScope == "EMAIL" || input.SubFormCodeEmailContract != null) em.SubFormCodeEmailContract = input.SubFormCodeEmailContract?.Trim();
            if (!partial || normScope == "EMAIL" || input.SubFormCodeEmailOTP != null) em.SubFormCodeEmailOTP = input.SubFormCodeEmailOTP?.Trim();
            if (normScope == "EMAIL" || input.SubFormCodeEmailAccessKey != null) em.SubFormCodeEmailAccessKey = input.SubFormCodeEmailAccessKey?.Trim();
            if (input.MailFrom != null) em.MailFrom = input.MailFrom.Trim();
            if (input.DisplayNameMailFrom != null) em.DisplayNameMailFrom = input.DisplayNameMailFrom.Trim();
            if (input.APIsSendMail != null) em.APIsSendMail = input.APIsSendMail.Trim();
            if (input.ApiKeySendMail != null) em.ApiKeySendMail = input.ApiKeySendMail.Trim();
            if (input.SolutionCodeSendMail != null) em.SolutionCodeSendMail = input.SolutionCodeSendMail.Trim();
            em.LogLUDTimeUTC = now;
            em.LogLUBy = actor;
        }

        // SMS (partial-safe & scope-safe)
        if (saveSms)
        {
            if (!partial || normScope == "SMS" || input.SubFormCodeContractSMS != null) sm.SubFormCodeContractSMS = input.SubFormCodeContractSMS?.Trim();
            if (!partial || normScope == "SMS" || input.SubFormCodeSMSOTP != null) sm.SubFormCodeSMSOTP = input.SubFormCodeSMSOTP?.Trim();
            if (normScope == "SMS" || input.SubFormCodeSMSAccessKey != null) sm.SubFormCodeSMSAccessKey = input.SubFormCodeSMSAccessKey?.Trim();
            if (input.SMSBrandName != null) sm.SMSBrandName = input.SMSBrandName.Trim();
            sm.LogLUDTimeUTC = now;
            sm.LogLUBy = actor;
        }

        // Zalo (partial-safe & scope-safe)
        if (saveZalo)
        {
            if (!partial || normScope == "ZALO" || input.SubFormCodeContractZaloUserId != null) za.SubFormCodeContractZaloUserId = input.SubFormCodeContractZaloUserId?.Trim();
            if (!partial || normScope == "ZALO" || input.SubFormCodeContractPhone != null) za.SubFormCodeContractPhone = input.SubFormCodeContractPhone?.Trim();
            if (!partial || normScope == "ZALO" || input.SubFormCodeOTP != null) za.SubFormCodeOTP = input.SubFormCodeOTP?.Trim();
            if (input.SubFormCodeAccessKeyZaloUserId != null) za.SubFormCodeAccessKeyZaloUserId = input.SubFormCodeAccessKeyZaloUserId?.Trim();
            if (input.SubFormCodeAccessKeyPhone != null) za.SubFormCodeAccessKeyPhone = input.SubFormCodeAccessKeyPhone?.Trim();
            if (input.AppID != null) za.AppID = input.AppID.Trim();
            if (input.ZaloOAID != null) za.ZaloOAID = input.ZaloOAID.Trim();
            if (input.FlagIsCustomApp.HasValue) za.FlagIsCustomApp = input.FlagIsCustomApp.Value;
            if (input.FlagIsConnect.HasValue) za.FlagIsConnect = input.FlagIsConnect.Value;
            if (input.AccessCode != null) za.AccessCode = input.AccessCode.Trim();
            if (input.AppSecret != null) za.AppSecret = input.AppSecret.Trim();
            if (input.AccessCodeVerify != null) za.AccessCodeVerify = input.AccessCodeVerify.Trim();
            if (input.AccessToken != null) za.AccessToken = input.AccessToken.Trim();
            if (input.RefreshToken != null) za.RefreshToken = input.RefreshToken.Trim();
            if (input.moa_OAID != null) za.moa_OAID = input.moa_OAID.Trim();
            if (input.moa_OAName != null) za.moa_OAName = input.moa_OAName.Trim();
            if (input.moa_OAAvatar != null) za.moa_OAAvatar = input.moa_OAAvatar.Trim();
            za.LogLUDTimeUTC = now;
            za.LogLUBy = actor;
        }

        if (validateSelectedForms)
        {
            if (ch.ChannelTypeContract == "EMAIL" && string.IsNullOrWhiteSpace(em.SubFormCodeEmailContract))
                return (false, "Mẫu gửi ký HĐ/TL Email chưa được chọn!", await GetChannelBundleAsync());
            if (ch.ChannelTypeContract == "SMS" && string.IsNullOrWhiteSpace(sm.SubFormCodeContractSMS))
                return (false, "Mẫu gửi ký HĐ/TL SMS chưa được chọn!", await GetChannelBundleAsync());
            if (ch.ChannelTypeContract == "ZALO" && string.IsNullOrWhiteSpace(za.SubFormCodeContractPhone) && string.IsNullOrWhiteSpace(za.SubFormCodeContractZaloUserId))
                return (false, "Mẫu gửi ký HĐ/TL Zalo chưa được chọn!", await GetChannelBundleAsync());

            if (ch.ChannelTypeOTP == "EMAIL" && string.IsNullOrWhiteSpace(em.SubFormCodeEmailOTP))
                return (false, "Mẫu gửi OTP HĐ/TL Email chưa được chọn!", await GetChannelBundleAsync());
            if (ch.ChannelTypeOTP == "SMS" && string.IsNullOrWhiteSpace(sm.SubFormCodeSMSOTP))
                return (false, "Mẫu gửi OTP HĐ/TL SMS chưa được chọn!", await GetChannelBundleAsync());
            if (ch.ChannelTypeOTP == "ZALO" && string.IsNullOrWhiteSpace(za.SubFormCodeOTP))
                return (false, "Mẫu gửi OTP HĐ/TL Zalo chưa được chọn!", await GetChannelBundleAsync());

            if (ch.ChannelTypeAccessKey == "EMAIL" && string.IsNullOrWhiteSpace(em.SubFormCodeEmailAccessKey))
                return (false, "Mẫu gửi AccessKey Email chưa được chọn!", await GetChannelBundleAsync());
            if (ch.ChannelTypeAccessKey == "SMS" && string.IsNullOrWhiteSpace(sm.SubFormCodeSMSAccessKey))
                return (false, "Mẫu gửi AccessKey SMS chưa được chọn!", await GetChannelBundleAsync());
            if (ch.ChannelTypeAccessKey == "ZALO" && string.IsNullOrWhiteSpace(za.SubFormCodeAccessKeyPhone) && string.IsNullOrWhiteSpace(za.SubFormCodeAccessKeyZaloUserId))
                return (false, "Mẫu gửi AccessKey Zalo chưa được chọn!", await GetChannelBundleAsync());
        }

        await db.SaveChangesAsync();
        return (true, "Cập nhật cấu hình kênh thành công!", await GetChannelBundleAsync());
    }

    public async Task<(bool ok, string msg, ChannelZaloConfig data)> ConnectZaloOaAsync(ZaloConnectInput input)
    {
        var za = await db.ChannelZaloConfigs.FirstOrDefaultAsync();
        if (za == null) { za = new ChannelZaloConfig(); db.ChannelZaloConfigs.Add(za); }
        za.AppID = string.IsNullOrWhiteSpace(input.AppID) ? "ZALO-APP-DEMO" : input.AppID.Trim();
        za.ZaloOAID = string.IsNullOrWhiteSpace(input.ZaloOAID) ? "284910384910" : input.ZaloOAID.Trim();
        za.moa_OAID = za.ZaloOAID;
        za.moa_OAName = string.IsNullOrWhiteSpace(input.OAName) ? "HTC QContract Official" : input.OAName.Trim();
        za.moa_OAAvatar = input.OAAvatar?.Trim() ?? "";
        za.AccessToken = string.IsNullOrWhiteSpace(input.AccessToken) ? "zalo_demo_access_" + Guid.NewGuid().ToString("N")[..8] : input.AccessToken.Trim();
        za.RefreshToken = string.IsNullOrWhiteSpace(input.RefreshToken) ? "zalo_demo_refresh_" + Guid.NewGuid().ToString("N")[..8] : input.RefreshToken.Trim();
        za.FlagIsConnect = true;
        za.LogLUDTimeUTC = DateTime.UtcNow;
        za.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        await db.SaveChangesAsync();
        return (true, "Kết nối Zalo OA thành công!", za);
    }

    public async Task<(bool ok, string msg)> DisconnectZaloOaAsync(string actor = "web")
    {
        var za = await db.ChannelZaloConfigs.FirstOrDefaultAsync();
        if (za != null)
        {
            za.AccessToken = "";
            za.RefreshToken = "";
            za.ZaloOAID = "";
            za.AppID = "";
            za.FlagIsConnect = false;
            za.LogLUDTimeUTC = DateTime.UtcNow;
            za.LogLUBy = actor;
            await db.SaveChangesAsync();
        }
        return (true, "Ngắt kết nối Zalo OA thành công!");
    }

    // ── 4: Mst_ColumnConfigGroup ────────────────────────────────────────

    public async Task<PagedResult<ColumnConfigGroup>> SearchColumnConfigGroupsAsync(string? keyword, int page = 0, int pageSize = 10)
    {
        page = Math.Max(0, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.ColumnConfigGroups.AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{EscapeLike(keyword)}%";
            q = q.Where(x => EF.Functions.Like(x.ColumnConfigGrpCode, pat, "\\")
                          || EF.Functions.Like(x.ColumnGrpName, pat, "\\")
                          || (x.ColumnGrpDesc != null && EF.Functions.Like(x.ColumnGrpDesc, pat, "\\")));
        }
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.ColumnConfigGrpCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<ColumnConfigGroup>(items, total, page, pageSize);
    }

    public async Task<ColumnConfigGroup?> GetColumnConfigGroupAsync(string code)
    {
        var c = NormCode(code);
        return await db.ColumnConfigGroups.FirstOrDefaultAsync(x => x.ColumnConfigGrpCode == c);
    }

    public async Task<(bool ok, string msg, ColumnConfigGroup? data)> CreateColumnConfigGroupAsync(ColumnConfigGroupInput input)
    {
        var code = NormCode(input.ColumnConfigGrpCode);
        if (string.IsNullOrEmpty(code)) return (false, "Mã nhóm không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ColumnGrpName)) return (false, "Tên nhóm không được trống!", null);
        if (input.ColumnGrpFormat < 0 || input.ColumnGrpFormat > 10) return (false, "Số chữ số phần thập phân phải từ 0 đến 10.", null);
        if (await db.ColumnConfigGroups.AnyAsync(x => x.ColumnConfigGrpCode == code))
            return (false, $"Mã nhóm '{code}' đã tồn tại.", null);

        var row = new ColumnConfigGroup
        {
            ColumnConfigGrpCode = code,
            ColumnGrpName = input.ColumnGrpName.Trim(),
            ColumnGrpFormat = input.ColumnGrpFormat,
            ColumnGrpDesc = input.ColumnGrpDesc?.Trim(),
            NetworkID = input.NetworkID?.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.ColumnConfigGroups.Add(row);
        await db.SaveChangesAsync();
        return (true, "Tạo mới nhóm cấu hình thành công!", row);
    }

    public async Task<(bool ok, string msg, ColumnConfigGroup? data)> UpdateColumnConfigGroupAsync(string code, ColumnConfigGroupPatchInput input)
    {
        var c = NormCode(code);
        var row = await db.ColumnConfigGroups.FirstOrDefaultAsync(x => x.ColumnConfigGrpCode == c);
        if (row == null) return (false, $"Không tìm thấy nhóm cấu hình '{code}'.", null);

        if (input.ColumnGrpName != null)
        {
            if (string.IsNullOrWhiteSpace(input.ColumnGrpName)) return (false, "Tên nhóm không được trống!", null);
            row.ColumnGrpName = input.ColumnGrpName.Trim();
        }
        if (input.ColumnGrpFormat.HasValue)
        {
            if (input.ColumnGrpFormat.Value < 0 || input.ColumnGrpFormat.Value > 10)
                return (false, "Số chữ số phần thập phân phải từ 0 đến 10.", null);
            row.ColumnGrpFormat = input.ColumnGrpFormat.Value;
        }
        if (input.ColumnGrpDesc != null) row.ColumnGrpDesc = input.ColumnGrpDesc.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        await db.SaveChangesAsync();
        return (true, "Cập nhật nhóm cấu hình thành công!", row);
    }

    public async Task<(bool ok, string msg)> DeleteColumnConfigGroupAsync(string code)
    {
        var c = NormCode(code);
        var row = await db.ColumnConfigGroups.FirstOrDefaultAsync(x => x.ColumnConfigGrpCode == c);
        if (row == null) return (false, $"Không tìm thấy nhóm cấu hình '{code}'.");
        db.ColumnConfigGroups.Remove(row);
        await db.SaveChangesAsync();
        return (true, "Xóa nhóm cấu hình thành công!");
    }

    // ── 5: Mst_FinishedContractReason ───────────────────────────────────

    public async Task<PagedResult<FinishedContractReason>> SearchFinishedReasonsAsync(string? keyword, string? flagActive, int page = 0, int pageSize = 10)
    {
        page = Math.Max(0, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.FinishedContractReasons.AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{EscapeLike(keyword)}%";
            q = q.Where(x => EF.Functions.Like(x.ContractFinishReasonCode, pat, "\\")
                          || EF.Functions.Like(x.ContractFinishReasonName, pat, "\\")
                          || (x.FinishDescription != null && EF.Functions.Like(x.FinishDescription, pat, "\\")));
        }
        if (flagActive == "1") q = q.Where(x => x.FlagActive);
        else if (flagActive == "0") q = q.Where(x => !x.FlagActive);

        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.ContractFinishReasonCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<FinishedContractReason>(items, total, page, pageSize);
    }

    public async Task<FinishedContractReason?> GetFinishedReasonAsync(string code)
    {
        var c = NormCode(code);
        return await db.FinishedContractReasons.FirstOrDefaultAsync(x => x.ContractFinishReasonCode == c);
    }

    public async Task<(bool ok, string msg, FinishedContractReason? data)> CreateFinishedReasonAsync(FinishedReasonInput input)
    {
        var code = NormCode(input.ContractFinishReasonCode);
        if (string.IsNullOrEmpty(code)) return (false, "Mã lý do không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContractFinishReasonName)) return (false, "Nội dung không được trống!", null);
        if (await db.FinishedContractReasons.AnyAsync(x => x.ContractFinishReasonCode == code))
            return (false, $"Mã lý do '{code}' đã tồn tại.", null);

        var finishType = string.IsNullOrWhiteSpace(input.FinishType) ? "FINISHED" : input.FinishType.Trim().ToUpperInvariant();
        if (!ValidFinishTypes.Contains(finishType))
            return (false, "Mst_FinishedContractReason_Invalid_FinishType: Loại kết thúc chỉ chấp nhận FINISHED hoặc STOPPED.", null);

        var row = new FinishedContractReason
        {
            ContractFinishReasonCode = code,
            ContractFinishReasonName = input.ContractFinishReasonName.Trim(),
            FinishType = finishType,
            FinishDescription = input.FinishDescription?.Trim(),
            NetworkID = input.NetworkID?.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.FinishedContractReasons.Add(row);
        await db.SaveChangesAsync();
        return (true, "Tạo mới nguyên nhân chấm dứt hợp đồng thành công!", row);
    }

    public async Task<(bool ok, string msg, FinishedContractReason? data)> UpdateFinishedReasonAsync(string code, FinishedReasonPatchInput input)
    {
        var c = NormCode(code);
        var row = await db.FinishedContractReasons.FirstOrDefaultAsync(x => x.ContractFinishReasonCode == c);
        if (row == null) return (false, $"Không tìm thấy lý do '{code}'.", null);

        if (input.ContractFinishReasonName != null)
        {
            if (string.IsNullOrWhiteSpace(input.ContractFinishReasonName)) return (false, "Nội dung không được trống!", null);
            row.ContractFinishReasonName = input.ContractFinishReasonName.Trim();
        }
        if (input.FinishType != null)
        {
            var ft = input.FinishType.Trim().ToUpperInvariant();
            if (!ValidFinishTypes.Contains(ft))
                return (false, "Mst_FinishedContractReason_Invalid_FinishType: Loại kết thúc chỉ chấp nhận FINISHED hoặc STOPPED.", null);
            row.FinishType = ft;
        }
        if (input.FinishDescription != null) row.FinishDescription = input.FinishDescription.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        await db.SaveChangesAsync();
        return (true, "Cập nhật nguyên nhân chấm dứt hợp đồng thành công!", row);
    }

    public async Task<(bool ok, string msg)> DeleteFinishedReasonAsync(string code)
    {
        var c = NormCode(code);
        var row = await db.FinishedContractReasons.FirstOrDefaultAsync(x => x.ContractFinishReasonCode == c);
        if (row == null) return (false, $"Không tìm thấy lý do '{code}'.");
        if (await db.Contracts.AnyAsync(x => x.ContractFinishReasonCode == c))
            return (false, $"Không thể xóa lý do '{code}' vì đang được sử dụng trên hợp đồng.");
        db.FinishedContractReasons.Remove(row);
        await db.SaveChangesAsync();
        return (true, "Xóa nguyên nhân chấm dứt hợp đồng thành công!");
    }

    public async Task<(bool ok, string msg, int imported, int skipped)> ImportFinishedReasonsCsvAsync(string csvContent, string actor = "web")
    {
        if (string.IsNullOrWhiteSpace(csvContent)) return (false, "File CSV rỗng.", 0, 0);
        int imported = 0, skipped = 0;
        var lines = csvContent.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            var cols = lines[i].Split(',').Select(s => s.Trim().Trim('"')).ToArray();
            if (i == 0 && cols[0].Equals("ContractFinishReasonCode", StringComparison.OrdinalIgnoreCase)) continue;
            if (cols.Length < 2 || string.IsNullOrWhiteSpace(cols[0]) || string.IsNullOrWhiteSpace(cols[1])) { skipped++; continue; }
            var code = NormCode(cols[0]);
            if (await db.FinishedContractReasons.AnyAsync(x => x.ContractFinishReasonCode == code)) { skipped++; continue; }
            var ft = cols.Length > 2 && !string.IsNullOrWhiteSpace(cols[2]) ? cols[2].ToUpperInvariant() : "FINISHED";
            if (!ValidFinishTypes.Contains(ft)) { skipped++; continue; }
            db.FinishedContractReasons.Add(new FinishedContractReason
            {
                ContractFinishReasonCode = code,
                ContractFinishReasonName = cols[1],
                FinishType = ft,
                FinishDescription = cols.Length > 3 ? cols[3] : null,
                FlagActive = cols.Length <= 4 || cols[4] != "0",
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = actor
            });
            imported++;
        }
        await db.SaveChangesAsync();
        return (true, $"Nhập {imported} lý do thành công (bỏ qua {skipped} dòng).", imported, skipped);
    }

    // ── 6-8: Mst_SubmissionForm + DetailOtherTemplate + DetailZNSTemplate

    public async Task<PagedResult<SubmissionForm>> SearchSubmissionFormsAsync(SubmissionFormFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var q = db.SubmissionForms.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.CheckedChannelType))
        {
            var chs = filter.CheckedChannelType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormCode).Where(s => !string.IsNullOrEmpty(s)).ToList();
            if (chs.Count > 0) q = q.Where(x => chs.Contains(x.ChannelType));
        }
        if (!string.IsNullOrWhiteSpace(filter.CheckedBulletinType))
        {
            var bts = filter.CheckedBulletinType.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormCode).Where(s => !string.IsNullOrEmpty(s)).ToList();
            if (bts.Count > 0) q = q.Where(x => bts.Contains(x.BulletinType));
        }
        if (!string.IsNullOrWhiteSpace(filter.CheckedStatusUse))
        {
            var sts = filter.CheckedStatusUse.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            bool has1 = sts.Contains("1");
            bool has0 = sts.Contains("0");
            if (has1 && !has0) q = q.Where(x => x.FlagActive);
            else if (has0 && !has1) q = q.Where(x => !x.FlagActive);
        }
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pat = $"%{EscapeLike(filter.Keyword)}%";
            q = q.Where(x => EF.Functions.Like(x.SubFormCode, pat, "\\")
                          || EF.Functions.Like(x.SubFormName, pat, "\\")
                          || (x.IDZNS != null && EF.Functions.Like(x.IDZNS, pat, "\\")));
        }

        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.SubFormCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<SubmissionForm>(items, total, page, pageSize);
    }

    public async Task<List<ParamContractSubmissForm>> GetParamContractSubmissFormsAsync()
        => await db.ParamContractSubmissForms.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.ParamContractCode).ToListAsync();

    public async Task<ZaloTemplateDtlVm> GetZnsTemplateDtlAsync(string idZns, string? subFormCode = null)
    {
        var code = idZns.Trim();
        var specs = new List<ZaloParamSpecDto>();

        if (code.Equals("ZNS-OTP-001", StringComparison.OrdinalIgnoreCase))
        {
            specs.Add(new ZaloParamSpecDto { Name = "otp", Require = true, Type = "STRING", MaxLength = 10 });
        }
        else if (code.Equals("ZNS-HD-001", StringComparison.OrdinalIgnoreCase))
        {
            specs.AddRange([
                new ZaloParamSpecDto { Name = "customer_name", Require = true, Type = "STRING", MaxLength = 80 },
                new ZaloParamSpecDto { Name = "contract_no", Require = true, Type = "STRING", MaxLength = 40 },
                new ZaloParamSpecDto { Name = "hotline", Require = false, Type = "STRING", MaxLength = 20 }
            ]);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(subFormCode))
            {
                var sc = NormCode(subFormCode);
                var existing = await db.SubmissionFormZnsItems.AsNoTracking().Where(x => x.SubFormCode == sc).ToListAsync();
                specs.AddRange(existing.Select(x => new ZaloParamSpecDto { Name = x.ParamContractCodeZNS }));
            }
            if (specs.Count == 0)
            {
                specs.AddRange([
                    new ZaloParamSpecDto { Name = "customer_name", Require = true },
                    new ZaloParamSpecDto { Name = "contract_no", Require = true }
                ]);
            }
        }

        return new ZaloTemplateDtlVm
        {
            TemplateId = code,
            TemplateName = $"Mẫu ZNS {code}",
            Status = "ENABLE",
            PreviewUrl = "",
            ListParams = specs
        };
    }

    public async Task<SubmissionFormDetailVm?> GetSubmissionFormDetailAsync(string subFormCode)
    {
        var code = NormCode(subFormCode);
        var form = await db.SubmissionForms
            .Include(x => x.Messages)
            .Include(x => x.ZnsParams)
            .FirstOrDefaultAsync(x => x.SubFormCode == code);
        if (form == null) return null;

        var sysParams = await GetParamContractSubmissFormsAsync();
        ZaloTemplateDtlVm? znsDtl = null;
        if (!string.IsNullOrWhiteSpace(form.IDZNS))
            znsDtl = await GetZnsTemplateDtlAsync(form.IDZNS, form.SubFormCode);

        return new SubmissionFormDetailVm
        {
            Form = form,
            Message = form.Messages.FirstOrDefault() ?? new SubmissionFormMessage { SubFormCode = form.SubFormCode },
            ZnsParams = form.ZnsParams.OrderBy(x => x.Id).ToList(),
            SystemParams = sysParams,
            ZnsTemplateDtl = znsDtl,
            IsCreate = false
        };
    }

    public async Task<SubmissionFormDetailVm> GetNewSubmissionFormModelAsync()
    {
        var sysParams = await GetParamContractSubmissFormsAsync();
        return new SubmissionFormDetailVm
        {
            Form = new SubmissionForm { ChannelType = "EMAIL", BulletinType = "CONTRACT", FlagActive = true },
            Message = new SubmissionFormMessage { SubTitle = "${NNTFullName} gửi ${ContractName}, số ${ContractNo}, ngày ${ContractCode}" },
            SystemParams = sysParams,
            IsCreate = true
        };
    }

    public async Task<(bool ok, string msg, SubmissionForm? data)> CreateSubmissionFormAsync(SubmissionFormUpsertInput input)
    {
        var code = NormCode(input.SubFormCode);
        if (string.IsNullOrEmpty(code)) return (false, "Mã mẫu không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.SubFormName)) return (false, "Tên mẫu không được trống!", null);
        var ch = NormCode(input.ChannelType);
        var bt = NormCode(input.BulletinType);
        if (!ValidChannelTypes.Contains(ch)) return (false, "Kênh gửi không hợp lệ (EMAIL/SMS/ZALO)!", null);
        if (!ValidBulletinTypes.Contains(bt)) return (false, "Loại bản tin không hợp lệ (CONTRACT/OTP)!", null);
        if (await db.SubmissionForms.AnyAsync(x => x.SubFormCode == code))
            return (false, $"Mã mẫu '{code}' đã tồn tại.", null);

        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var now = DateTime.UtcNow;
        var form = new SubmissionForm
        {
            SubFormCode = code,
            SubFormName = input.SubFormName.Trim(),
            ChannelType = ch,
            BulletinType = bt,
            IDZNS = string.IsNullOrWhiteSpace(input.IDZNS) ? null : input.IDZNS.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };

        if (ch == "ZALO" && !string.IsNullOrEmpty(form.IDZNS))
        {
            foreach (var zp in input.ZnsParams ?? [])
            {
                if (string.IsNullOrWhiteSpace(zp.ParamContractCodeZNS)) continue;
                var srcType = zp.SourceDataType?.Trim().ToUpperInvariant();
                form.ZnsParams.Add(new SubmissionFormZns
                {
                    SubFormCode = code,
                    ParamContractCodeZNS = zp.ParamContractCodeZNS.Trim(),
                    SourceDataType = srcType,
                    ParamContractCode = srcType == "SYS" ? zp.ParamContractCode?.Trim().ToUpperInvariant() : null,
                    ParamValue = srcType == "INPUT" ? zp.ParamValue?.Trim() : null,
                    ParamContractName = zp.ParamContractName?.Trim(),
                    ParamContractType = zp.ParamContractType?.Trim(),
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
        }
        else
        {
            form.Messages.Add(new SubmissionFormMessage
            {
                SubFormCode = code,
                SubTitle = input.SubTitle?.Trim(),
                Message = input.Message ?? "",
                FlagActive = true,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        db.SubmissionForms.Add(form);
        await db.SaveChangesAsync();
        return (true, "Tạo mới mẫu gửi thành công!", form);
    }

    public async Task<(bool ok, string msg, SubmissionForm? data)> PatchSubmissionFormAsync(string subFormCode, SubmissionFormPatchInput input)
    {
        var code = NormCode(subFormCode);
        var form = await db.SubmissionForms
            .Include(x => x.Messages)
            .Include(x => x.ZnsParams)
            .FirstOrDefaultAsync(x => x.SubFormCode == code);
        if (form == null) return (false, $"Không tìm thấy mẫu '{subFormCode}'.", null);

        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        if (input.SubFormName != null)
        {
            if (string.IsNullOrWhiteSpace(input.SubFormName)) return (false, "Tên mẫu không được trống!", null);
            form.SubFormName = input.SubFormName.Trim();
        }
        if (input.ChannelType != null)
        {
            var ch = NormCode(input.ChannelType);
            if (!ValidChannelTypes.Contains(ch)) return (false, "Kênh gửi không hợp lệ!", null);
            form.ChannelType = ch;
        }
        if (input.BulletinType != null)
        {
            var bt = NormCode(input.BulletinType);
            if (!ValidBulletinTypes.Contains(bt)) return (false, "Loại bản tin không hợp lệ!", null);
            form.BulletinType = bt;
        }
        if (input.IDZNS != null) form.IDZNS = string.IsNullOrWhiteSpace(input.IDZNS) ? null : input.IDZNS.Trim();
        if (input.FlagActive.HasValue) form.FlagActive = input.FlagActive.Value;
        form.LogLUDTimeUTC = now;
        form.LogLUBy = actor;

        if (input.Message != null || input.SubTitle != null)
        {
            var msgRow = form.Messages.FirstOrDefault();
            if (msgRow == null)
            {
                msgRow = new SubmissionFormMessage { SubmissionFormId = form.Id, SubFormCode = form.SubFormCode, FlagActive = true };
                form.Messages.Add(msgRow);
            }
            if (input.SubTitle != null) msgRow.SubTitle = input.SubTitle.Trim();
            if (input.Message != null) msgRow.Message = input.Message;
            msgRow.LogLUDTimeUTC = now;
            msgRow.LogLUBy = actor;
        }

        if (input.ZnsParams != null)
        {
            db.SubmissionFormZnsItems.RemoveRange(form.ZnsParams);
            form.ZnsParams.Clear();
            foreach (var zp in input.ZnsParams)
            {
                if (string.IsNullOrWhiteSpace(zp.ParamContractCodeZNS)) continue;
                var srcType = zp.SourceDataType?.Trim().ToUpperInvariant();
                form.ZnsParams.Add(new SubmissionFormZns
                {
                    SubmissionFormId = form.Id,
                    SubFormCode = form.SubFormCode,
                    ParamContractCodeZNS = zp.ParamContractCodeZNS.Trim(),
                    SourceDataType = srcType,
                    ParamContractCode = srcType == "SYS" ? zp.ParamContractCode?.Trim().ToUpperInvariant() : null,
                    ParamValue = srcType == "INPUT" ? zp.ParamValue?.Trim() : null,
                    ParamContractName = zp.ParamContractName?.Trim(),
                    ParamContractType = zp.ParamContractType?.Trim(),
                    FlagActive = true,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        return (true, "Cập nhật mẫu gửi thành công!", form);
    }

    public async Task<(bool ok, string msg, SubmissionForm? data)> CopySubmissionFormAsync(string sourceCode, string newCode, string? newName, string actor = "web")
    {
        var src = await GetSubmissionFormDetailAsync(sourceCode);
        if (src == null) return (false, $"Không tìm thấy mẫu nguồn '{sourceCode}'.", null);
        var nc = NormCode(newCode);
        if (string.IsNullOrEmpty(nc)) nc = $"{src.Form.SubFormCode}_COPY_{DateTime.UtcNow:HHmmss}";

        return await CreateSubmissionFormAsync(new SubmissionFormUpsertInput
        {
            SubFormCode = nc,
            SubFormName = string.IsNullOrWhiteSpace(newName) ? $"{src.Form.SubFormName} (Bản sao)" : newName.Trim(),
            ChannelType = src.Form.ChannelType,
            BulletinType = src.Form.BulletinType,
            IDZNS = src.Form.IDZNS,
            FlagActive = src.Form.FlagActive,
            SubTitle = src.Message.SubTitle,
            Message = src.Message.Message,
            ZnsParams = src.ZnsParams.Select(z => new SubmissionFormZnsItemInput
            {
                ParamContractCodeZNS = z.ParamContractCodeZNS,
                SourceDataType = z.SourceDataType,
                ParamContractCode = z.ParamContractCode,
                ParamValue = z.ParamValue,
                ParamContractName = z.ParamContractName,
                ParamContractType = z.ParamContractType
            }).ToList(),
            Actor = actor
        });
    }

    public async Task<(bool ok, string msg)> DeleteSubmissionFormAsync(string subFormCode)
    {
        var code = NormCode(subFormCode);
        var form = await db.SubmissionForms.FirstOrDefaultAsync(x => x.SubFormCode == code);
        if (form == null) return (false, $"Không tìm thấy mẫu '{subFormCode}'.");

        bool inUse = await db.ChannelEmailConfigs.AnyAsync(x => x.SubFormCodeEmailContract == code || x.SubFormCodeEmailOTP == code || x.SubFormCodeEmailAccessKey == code)
                  || await db.ChannelSmsConfigs.AnyAsync(x => x.SubFormCodeContractSMS == code || x.SubFormCodeSMSOTP == code || x.SubFormCodeSMSAccessKey == code)
                  || await db.ChannelZaloConfigs.AnyAsync(x => x.SubFormCodeContractZaloUserId == code || x.SubFormCodeContractPhone == code || x.SubFormCodeOTP == code || x.SubFormCodeAccessKeyZaloUserId == code || x.SubFormCodeAccessKeyPhone == code);
        if (inUse)
            return (false, $"Không thể xóa mẫu '{code}' vì đang được gán trong Cấu hình kênh gửi.");

        db.SubmissionForms.Remove(form);
        await db.SaveChangesAsync();
        return (true, "Xóa mẫu gửi thành công!");
    }

    // ── 9: Sys_Access / GetFunction ─────────────────────────────────────

    public async Task<(List<SysObject> Menus, List<SysAccess> Accesses)> GetSysAccessIndexAsync(string? keyword = null, string? selectedMenuCode = null)
    {
        var q = db.SysObjects.Where(x => x.ObjectType == "MENU" && x.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{EscapeLike(keyword)}%";
            q = q.Where(x => EF.Functions.Like(x.ObjectCode, pat, "\\") || EF.Functions.Like(x.ObjectName, pat, "\\"));
        }
        var menus = await q.AsNoTracking().OrderBy(x => x.ObjectCode).ToListAsync();
        var targetMenu = !string.IsNullOrWhiteSpace(selectedMenuCode)
            ? NormCode(selectedMenuCode)
            : menus.FirstOrDefault()?.ObjectCode;
        var accesses = string.IsNullOrEmpty(targetMenu) ? [] : await GetMenuAccessDetailsAsync(targetMenu);
        return (menus, accesses);
    }

    public async Task<List<SysAccess>> GetMenuAccessDetailsAsync(string menuObjectCode)
    {
        var code = NormCode(menuObjectCode);
        return await db.SysAccesses.AsNoTracking().Where(x => x.ObjectCode == code).OrderBy(x => x.GroupCode).ToListAsync();
    }

    public async Task<MenuFunctionsVm> GetMenuFunctionAssignmentAsync(string menuObjectCode)
    {
        var code = NormCode(menuObjectCode);
        var menu = await db.SysObjects.AsNoTracking().FirstOrDefaultAsync(x => x.ObjectCode == code);
        var funcs = await db.SysObjects.AsNoTracking().Where(x => x.ObjectType == "FUNC" && x.FlagActive).OrderBy(x => x.ObjectCode).ToListAsync();
        var selected = await db.SysObjectFunctions
            .Where(x => x.MenuObjectCode == code)
            .Select(x => x.FunctionObjectCode)
            .ToListAsync();

        return new MenuFunctionsVm
        {
            MenuObjectCode = code,
            MenuObjectName = menu?.ObjectName,
            AllFunctions = funcs,
            SelectedFunctionCodes = selected
        };
    }

    public async Task<(bool ok, string msg, int assignedCount)> SaveMenuFunctionsAsync(string menuObjectCode, List<string> functionCodes, string actor = "web")
    {
        var menuCode = NormCode(menuObjectCode);
        if (string.IsNullOrEmpty(menuCode)) return (false, "Mã Menu không được trống!", 0);
        if (!await db.SysObjects.AnyAsync(x => x.ObjectCode == menuCode))
            return (false, $"Không tìm thấy Menu '{menuCode}'.", 0);

        var distinctFuncs = (functionCodes ?? []).Select(NormCode).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
        var validObjs = await db.SysObjects.Where(x => distinctFuncs.Contains(x.ObjectCode)).ToDictionaryAsync(x => x.ObjectCode);
        var now = DateTime.UtcNow;

        var existingMappings = await db.SysObjectFunctions.Where(x => x.MenuObjectCode == menuCode).ToListAsync();
        db.SysObjectFunctions.RemoveRange(existingMappings);

        foreach (var fc in distinctFuncs)
        {
            if (!validObjs.ContainsKey(fc)) continue;
            db.SysObjectFunctions.Add(new SysObjectFunction
            {
                MenuObjectCode = menuCode,
                FunctionObjectCode = fc,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }

        // Recompute union tất cả MENU + BUTTON + FUNC thuộc các MENU còn lại của mỗi nhóm (không xóa nhầm FUNC dùng chung bởi MENU khác)
        await db.SaveChangesAsync();
        var groupsWithMenu = await db.SysAccesses.Where(x => x.ObjectCode == menuCode).Select(x => x.GroupCode).Distinct().ToListAsync();
        if (groupsWithMenu.Count > 0)
        {
            var allObjsByCode = await db.SysObjects.ToDictionaryAsync(x => x.ObjectCode);
            var allMenuFuncs = await db.SysObjectFunctions.AsNoTracking().ToListAsync();
            foreach (var gc in groupsWithMenu)
            {
                var currentAccesses = await db.SysAccesses.Where(x => x.GroupCode == gc).ToListAsync();
                var baseCodes = currentAccesses
                    .Where(x => allObjsByCode.TryGetValue(x.ObjectCode, out var o) && o.ObjectType != "FUNC")
                    .Select(x => x.ObjectCode)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var menuCodesOfGroup = baseCodes
                    .Where(c => allObjsByCode.TryGetValue(c, out var o) && o.ObjectType == "MENU")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var desired = new HashSet<string>(baseCodes, StringComparer.OrdinalIgnoreCase);
                foreach (var mf in allMenuFuncs.Where(mf => menuCodesOfGroup.Contains(mf.MenuObjectCode)))
                    desired.Add(mf.FunctionObjectCode);

                var toRemove = currentAccesses.Where(x => !desired.Contains(x.ObjectCode)).ToList();
                if (toRemove.Count > 0) db.SysAccesses.RemoveRange(toRemove);

                var existingSet = currentAccesses.Select(x => x.ObjectCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var oc in desired.Where(c => !existingSet.Contains(c)))
                {
                    if (!allObjsByCode.TryGetValue(oc, out var obj)) continue;
                    db.SysAccesses.Add(new SysAccess
                    {
                        GroupCode = gc,
                        ObjectCode = oc,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor,
                        so_ObjectCode = obj.ObjectCode,
                        so_ObjectName = obj.ObjectName,
                        so_ServiceCode = obj.ServiceCode,
                        so_ObjectType = obj.ObjectType,
                        so_FlagExecModal = obj.FlagExecModal,
                        so_FlagActive = obj.FlagActive
                    });
                }
            }
            await db.SaveChangesAsync();
        }
        var msg = distinctFuncs.Count == 0 ? "Xóa FUNC khỏi Menu thành công!" : "Gán FUNC vào Menu thành công!";
        return (true, msg, distinctFuncs.Count);
    }

    // ── 10: Sys_Group / GetSysObject ────────────────────────────────────

    public async Task<PagedResult<SysGroup>> SearchSysGroupsAsync(string? groupName, int page = 0, int pageSize = 10)
    {
        page = Math.Max(0, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = db.SysGroups.AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupName))
        {
            var pat = $"%{EscapeLike(groupName)}%";
            q = q.Where(x => EF.Functions.Like(x.GroupName, pat, "\\") || EF.Functions.Like(x.GroupCode, pat, "\\"));
        }
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.GroupCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<SysGroup>(items, total, page, pageSize);
    }

    public async Task<SysGroup?> GetSysGroupAsync(string groupCode)
    {
        var c = NormCode(groupCode);
        return await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == c);
    }

    public async Task<(bool ok, string msg, SysGroup? data)> CreateSysGroupAsync(SysGroupInput input)
    {
        var code = NormCode(input.GroupCode);
        if (string.IsNullOrEmpty(code)) return (false, "Mã nhóm người dùng không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.GroupName)) return (false, "Tên nhóm người dùng không được trống!", null);
        if (await db.SysGroups.AnyAsync(x => x.GroupCode == code))
            return (false, $"Mã nhóm '{code}' đã tồn tại.", null);

        var row = new SysGroup
        {
            GroupCode = code,
            GroupName = input.GroupName.Trim(),
            MST = input.MST?.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.SysGroups.Add(row);
        await db.SaveChangesAsync();
        return (true, "Tạo nhóm người dùng thành công!", row);
    }

    public async Task<(bool ok, string msg, SysGroup? data)> UpdateSysGroupAsync(string groupCode, SysGroupPatchInput input)
    {
        var c = NormCode(groupCode);
        var row = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == c);
        if (row == null) return (false, $"Không tìm thấy nhóm '{groupCode}'.", null);

        if (input.GroupName != null)
        {
            if (string.IsNullOrWhiteSpace(input.GroupName)) return (false, "Tên nhóm người dùng không được trống!", null);
            row.GroupName = input.GroupName.Trim();
        }
        if (input.MST != null) row.MST = input.MST.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        await db.SaveChangesAsync();
        return (true, "Cập nhật nhóm người dùng thành công!", row);
    }

    public async Task<(bool ok, string msg)> DeleteSysGroupAsync(string groupCode)
    {
        var c = NormCode(groupCode);
        var row = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == c);
        if (row == null) return (false, $"Không tìm thấy nhóm '{groupCode}'.");
        var accesses = await db.SysAccesses.Where(x => x.GroupCode == c).ToListAsync();
        db.SysAccesses.RemoveRange(accesses);
        db.SysGroups.Remove(row);
        await db.SaveChangesAsync();
        return (true, "Xóa nhóm người dùng thành công!");
    }

    public async Task<GroupObjectsVm> GetGroupObjectsAssignmentAsync(string groupCode)
    {
        var c = NormCode(groupCode);
        var grp = await db.SysGroups.AsNoTracking().FirstOrDefaultAsync(x => x.GroupCode == c);
        var objs = await db.SysObjects.AsNoTracking().Where(x => x.FlagActive && x.ObjectType != "FUNC").OrderBy(x => x.ObjectType).ThenBy(x => x.ObjectCode).ToListAsync();
        var accesses = await db.SysAccesses.AsNoTracking().Where(x => x.GroupCode == c).OrderBy(x => x.ObjectCode).ToListAsync();
        return new GroupObjectsVm
        {
            GroupCode = c,
            GroupName = grp?.GroupName,
            AllObjects = objs,
            AssignedAccesses = accesses
        };
    }

    public async Task<(bool ok, string msg, int assignedCount)> SaveGroupObjectsAsync(string groupCode, List<string> objectCodes, string actor = "web")
    {
        var gc = NormCode(groupCode);
        if (string.IsNullOrEmpty(gc)) return (false, "Mã nhóm không được trống!", 0);
        if (!await db.SysGroups.AnyAsync(x => x.GroupCode == gc))
            return (false, $"Không tìm thấy nhóm '{gc}'.", 0);

        var distinctCodes = (objectCodes ?? []).Select(NormCode).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
        var allObjs = await db.SysObjects.ToDictionaryAsync(x => x.ObjectCode);

        // ResolveObjects: nếu chọn MENU thì tự động gán kèm các FUNC thuộc Menu đó (giống Sys_GroupController.cs)
        var resolved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var menuCodes = new List<string>();
        foreach (var oc in distinctCodes)
        {
            if (!allObjs.TryGetValue(oc, out var obj)) continue;
            resolved.Add(oc);
            if (obj.ObjectType == "MENU") menuCodes.Add(oc);
        }
        if (menuCodes.Count > 0)
        {
            var extraFuncs = await db.SysObjectFunctions
                .Where(x => menuCodes.Contains(x.MenuObjectCode))
                .Select(x => x.FunctionObjectCode)
                .ToListAsync();
            foreach (var ef in extraFuncs) resolved.Add(ef);
        }

        var oldAccess = await db.SysAccesses.Where(x => x.GroupCode == gc).ToListAsync();
        db.SysAccesses.RemoveRange(oldAccess);

        var now = DateTime.UtcNow;
        int added = 0;
        foreach (var oc in resolved.OrderBy(x => x))
        {
            allObjs.TryGetValue(oc, out var obj);
            db.SysAccesses.Add(new SysAccess
            {
                GroupCode = gc,
                ObjectCode = oc,
                LogLUDTimeUTC = now,
                LogLUBy = actor,
                so_ObjectCode = obj?.ObjectCode ?? oc,
                so_ObjectName = obj?.ObjectName ?? oc,
                so_ServiceCode = obj?.ServiceCode,
                so_ObjectType = obj?.ObjectType,
                so_FlagExecModal = obj?.FlagExecModal,
                so_FlagActive = obj?.FlagActive ?? true
            });
            added++;
        }

        await db.SaveChangesAsync();
        var msg = added == 0 ? "Xóa module khỏi nhóm thành công!" : "Gán module vào nhóm người dùng thành công!";
        return (true, msg, added);
    }
}
