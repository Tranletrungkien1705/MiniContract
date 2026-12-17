using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

// ═══════════════════════════════════════════════════════════════════════
// DTOs & ViewModels cho 12 màn Turbo-B Wave 3
// ═══════════════════════════════════════════════════════════════════════

public class ChangePasswordInput
{
    public string UserCode { get; set; } = "";
    public string? PassOld { get; set; }
    public string PassNew { get; set; } = "";
    public string ConfPass { get; set; } = "";
    public string? Actor { get; set; }
}

public class StopServiceInput
{
    public string UserCode { get; set; } = "";
    public string ServiceStopReason { get; set; } = "1";
    public string? ServiceStopDetails { get; set; }
    public string? SignData { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class StopServicePatchInput
{
    public string? ServiceStopReason { get; set; }
    public string? ServiceStopDetails { get; set; }
    public string? SignData { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class StopServicePageVm
{
    public string SelectedUserCode { get; set; } = "";
    public SysUser? SelectedUser { get; set; }
    public List<SysUser> Users { get; set; } = [];
    public List<SysUserStopService> Requests { get; set; } = [];
    public SysUserStopService? CurrentDraft { get; set; }
    public Dictionary<string, string> ReasonCatalog { get; set; } = [];
}

public class InvoiceLicenseInput
{
    public string MST { get; set; } = "";
    public string? NetworkID { get; set; }
    public string? PackageId { get; set; }
    public decimal TotalQty { get; set; }
    public decimal TotalQtyIssued { get; set; }
    public decimal? TotalQtyUsed { get; set; }
    public decimal? TotalQtyCancel { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? LicStatus { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class InvoiceLicensePatchInput
{
    public string? NetworkID { get; set; }
    public string? PackageId { get; set; }
    public decimal? TotalQty { get; set; }
    public decimal? TotalQtyIssued { get; set; }
    public decimal? TotalQtyUsed { get; set; }
    public decimal? TotalQtyCancel { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? LicStatus { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class DashboardWave3Vm
{
    public string MST { get; set; } = "";
    public string Today { get; set; } = "";
    public List<RptContractForDashboard> SummaryRows { get; set; } = [];
    public List<InvoiceLicense> Licenses { get; set; } = [];
    public decimal ContractCreateDate { get; set; }
    public decimal ContractPending { get; set; }
    public decimal ContractDateInDay { get; set; }
    public decimal ValInDay { get; set; }
    public decimal ContractDateInWeek { get; set; }
    public decimal ValInWeek { get; set; }
    public decimal ContractDateInMonth { get; set; }
    public decimal ValInMonth { get; set; }
    public decimal ContractDateInYear { get; set; }
    public decimal ValInYear { get; set; }
    public decimal ContractCreatePending { get; set; }
    public decimal PendingForUser { get; set; }
    public decimal PendingForOther { get; set; }
}

public class NotificationSettingSaveInput
{
    public string? UserCode { get; set; }
    public string? NetworkId { get; set; }
    public bool? Sound { get; set; }
    public bool? Popup { get; set; }
    public List<NotificationSettingItemInput>? Items { get; set; }
    public string? Actor { get; set; }
}

public class NotificationSettingItemInput
{
    public string SolutionCode { get; set; } = "";
    public string? SolutionName { get; set; }
    public string? TypeCode { get; set; }
    public string? Description { get; set; }
    public bool? Enable { get; set; }
}

public class NotificationSettingPageVm
{
    public NotificationSettingRecord Setting { get; set; } = new();
    public List<NotificationSettingItemRecord> SolutionItems { get; set; } = [];
    public List<NotificationSettingItemRecord> SystemItems { get; set; } = [];
}

public class ProductPopupSearchFilter
{
    public string? ProductCodeUserName { get; set; }
    public string? ProductGrpCode { get; set; }
    public bool CkbProduct { get; set; }
    public bool CkbServices { get; set; }
    public bool CkbCombo { get; set; }
    public bool? FlagActive { get; set; }
    public string? AttributeCode { get; set; }
    public string? AttributeValue { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 20;
}

public class ProductPopupSearchVm
{
    public ProductPopupSearchFilter Filter { get; set; } = new();
    public PagedResult<Product> Result { get; set; } = new([], 0, 0, 20);
    public List<ProductGroup> ProductGroups { get; set; } = [];
    public List<ProductAttribute> Attributes { get; set; } = [];
}

public class OrdOrderPOInput
{
    public string OrderPONo { get; set; } = "";
    public string? AreaCode { get; set; }
    public string? AreaName { get; set; }
    public string? DealerCode { get; set; }
    public string? mdls_DealerSubName { get; set; }
    public string? CustomerCode { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductName { get; set; }
    public decimal TotalValOrdActual { get; set; }
    public decimal TotalValDiscountActual { get; set; }
    public decimal TotalValPaid { get; set; }
    public string? OrdStatus { get; set; }
    public DateTime? OrderDate { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class OrdOrderPOPatchInput
{
    public string? AreaCode { get; set; }
    public string? AreaName { get; set; }
    public string? DealerCode { get; set; }
    public string? mdls_DealerSubName { get; set; }
    public string? CustomerCode { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductName { get; set; }
    public decimal? TotalValOrdActual { get; set; }
    public decimal? TotalValDiscountActual { get; set; }
    public decimal? TotalValPaid { get; set; }
    public string? OrdStatus { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class OrderPOPageVm
{
    public string Keyword { get; set; } = "";
    public string OrdStatus { get; set; } = "";
    public PagedResult<OrdOrderPO> Page { get; set; } = new([], 0, 0, 20);
    public decimal SumTotalValOrdActual { get; set; }
    public decimal SumTotalValDiscountActual { get; set; }
    public decimal SumTotalPriceAfterDiscount { get; set; }
    public decimal SumTotalValPaid { get; set; }
    public decimal SumTotalValRemain { get; set; }
}

public class ZaloCustomerInput
{
    public string? ZaloOAID { get; set; }
    public string user_id { get; set; } = "";
    public string display_name { get; set; } = "";
    public string? user_gender { get; set; }
    public string? user_id_by_app { get; set; }
    public string? avatar { get; set; }
    public string? PhoneNo { get; set; }
    public string? CustomerCodeSys { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class ZaloCustomerPatchInput
{
    public string? ZaloOAID { get; set; }
    public string? display_name { get; set; }
    public string? user_gender { get; set; }
    public string? user_id_by_app { get; set; }
    public string? avatar { get; set; }
    public string? PhoneNo { get; set; }
    public string? CustomerCodeSys { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class ZaloCustomerPageVm
{
    public string TxtSearch { get; set; } = "";
    public string ZaloOAID { get; set; } = "";
    public List<ZaloCustomerInfo> Users { get; set; } = [];
    public List<Customer> Customers { get; set; } = [];
}

public enum Wave3SigningStatus
{
    Pending = 0,
    Waiting = 1,
    Signed = 2,
    Finished = 3,
    Canceled = 4
}

public class CustomerSigningVm
{
    public Wave3SigningStatus Status { get; set; }
    public string NetworkID { get; set; } = "NET01";
    public string OrgID { get; set; } = "";
    public string MST { get; set; } = "";
    public string ContractTitle { get; set; } = "";
    public string ContractNo { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string FileUrl { get; set; } = "";
    public bool IsOrgCreate { get; set; }
    public string UserCodeSysSign { get; set; } = "";
    public string UserNameSign { get; set; } = "";
    public string UserEmailSign { get; set; } = "";
    public string UserPhoneSign { get; set; } = "";
    public string PartyCode { get; set; } = "";
    public string UserToken { get; set; } = "";
    public bool CheckOTP { get; set; }
    public List<ContractElement> ContractElementList { get; set; } = [];
    public List<ContractParty> Parties { get; set; } = [];
    public ContractVerifyOtp? LatestOtp { get; set; }
    public string? ErrorMessage { get; set; }
}

public class CustomerSignSubmitInput
{
    public string UserToken { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public string? AccessKey { get; set; }
    public string? OtpCode { get; set; }
    public string? SignType { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? SigningReason { get; set; }
    public string? SignatureImageBase64 { get; set; }
    public string? SignMode { get; set; }
    public string? SignerDisplayName { get; set; }
    public string? Actor { get; set; }
}

public class GeneratePartyOtpInput
{
    public string ContractCode { get; set; } = "";
    public string? UserCodeSign { get; set; }
    public string? PartyCode { get; set; }
    public string? ChannelType { get; set; }
    public string? Recipient { get; set; }
    public string? Actor { get; set; }
}

public class PartyOtpModalVm
{
    public string ContractCode { get; set; } = "";
    public string UserCodeSign { get; set; } = "";
    public string PartyCode { get; set; } = "";
    public List<Contract> Contracts { get; set; } = [];
    public List<ContractVerifyOtp> Otps { get; set; } = [];
    public ContractVerifyOtp? ActiveOtp { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════
// Interface & Service Implementation
// ═══════════════════════════════════════════════════════════════════════

public interface ITurboBWave3Service
{
    // 1-3: Sys_User ChangePassword / ShowPopupChangePassword / ShowPopupChangePasswordCheckOld
    Task<List<SysUser>> ListUsersAsync();
    Task<(bool ok, string msg)> ChangePasswordAsync(ChangePasswordInput input);
    Task<(bool ok, string msg)> ChangePasswordCheckOldAsync(ChangePasswordInput input);

    // 4: Sys_User StopService
    Task<StopServicePageVm> GetStopServicePageAsync(string? userCode = null);
    Task<SysUserStopService?> GetStopServiceByIdAsync(int id);
    Task<(bool ok, string msg, SysUserStopService? data)> SaveStopServiceDraftAsync(StopServiceInput input);
    Task<(bool ok, string msg, SysUserStopService? data)> SubmitStopServiceAsync(StopServiceInput input);
    Task<(bool ok, string msg, SysUserStopService? data)> PatchStopServiceAsync(int id, StopServicePatchInput input);

    // 5-6: DashboardSummary & DashboardLicense
    Task<DashboardWave3Vm> GetDashboardAsync(string? mst = null, string? userCode = null);
    Task<(bool ok, string msg, InvoiceLicense? data)> UpsertLicenseAsync(InvoiceLicenseInput input);
    Task<(bool ok, string msg, InvoiceLicense? data)> PatchLicenseAsync(string mst, InvoiceLicensePatchInput input);

    // 7: Notification/Setting
    Task<NotificationSettingPageVm> GetNotificationSettingAsync(string? userCode = null);
    Task<(bool ok, string msg, NotificationSettingPageVm data)> SaveNotificationSettingAsync(NotificationSettingSaveInput input, bool partial = false);

    // 8: Mst_Product/SearchProduct
    Task<ProductPopupSearchVm> SearchProductsPopupAsync(ProductPopupSearchFilter filter);

    // 9: Mst_Product/BindDataOrd_Ord_OrderPO
    Task<OrderPOPageVm> SearchOrderPOsAsync(string? keyword, string? ordStatus, int page = 0, int pageSize = 20);
    Task<OrdOrderPO?> GetOrderPOAsync(string orderPoNo);
    Task<(bool ok, string msg, OrdOrderPO? data)> CreateOrderPOAsync(OrdOrderPOInput input);
    Task<(bool ok, string msg, OrdOrderPO? data)> UpdateOrderPOAsync(string orderPoNo, OrdOrderPOPatchInput input);
    Task<(bool ok, string msg, OrdOrderPO? data)> ApproveOrderPOAsync(string orderPoNo, string actor = "web");
    Task<(bool ok, string msg)> DeleteOrderPOAsync(string orderPoNo);
    Task<byte[]> ExportOrderPOsCsvAsync(string? keyword, string? ordStatus);

    // 10: Mst_Customer/BindDataZaloCustomerInfo
    Task<ZaloCustomerPageVm> SearchZaloCustomersAsync(string? txtSearch);
    Task<ZaloCustomerInfo?> GetZaloCustomerAsync(string userId);
    Task<(bool ok, string msg, ZaloCustomerInfo? data)> UpsertZaloCustomerAsync(ZaloCustomerInput input);
    Task<(bool ok, string msg, ZaloCustomerInfo? data)> PatchZaloCustomerAsync(string userId, ZaloCustomerPatchInput input);
    Task<(bool ok, string msg, Customer? customer)> BindZaloUserToCustomerAsync(string customerCode, string zaloUserId, string actor = "web");

    // 11-12: ESign CustomerSign & ShowModalPopupPartySign_QRCode
    Task<CustomerSigningVm> GetCustomerSigningModelAsync(string? tokenOrContractCode);
    Task<PartyOtpModalVm> GetPartyOtpModalAsync(string? contractCode);
    Task<(bool ok, string msg, ContractVerifyOtp? data)> GeneratePartyOtpAsync(GeneratePartyOtpInput input);
    Task<(bool ok, string msg, ContractVerifyOtp? data)> VerifyPartyOtpAsync(string contractCode, string? userCodeSign, string otpCode, string actor = "web");
    Task<(bool ok, string msg, CustomerSigningVm data)> SubmitCustomerSignAsync(CustomerSignSubmitInput input);
}

public class TurboBWave3Service(AppDbContext db, ISignatureService? signatureService = null) : ITurboBWave3Service
{
    private readonly ISignatureService _signer = signatureService ?? new SignatureService();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> _otpFailedAttempts = new();
    private const int MaxOtpFailedAttempts = 5;
    public static readonly IReadOnlyDictionary<string, string> StopReasonLabels = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["1"] = "Chuyển đổi nhà cung cấp dịch vụ",
        ["2"] = "Ngừng kinh doanh / Giải thể",
        ["3"] = "Tạm dừng sử dụng dịch vụ",
        ["4"] = "Lý do khác"
    };

    private static readonly HashSet<string> ValidOrderStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "PENDING", "APPROVE", "DELIVERY", "FINISH", "CANCEL"
    };

    private static readonly HashSet<string> ExcludedNotifySolutions = new(StringComparer.OrdinalIgnoreCase)
    {
        "CUSTOMERCENTER", "CUSCENTER", "PRODUCTCENTER", "PRDCENTER"
    };

    private static string EscapeLike(string s) => s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    private static string NormCode(string? s) => (s ?? "").Trim().ToUpperInvariant();

    // ── 1-3: Sys_User ChangePassword / CheckOld ─────────────────────────
    public async Task<List<SysUser>> ListUsersAsync()
        => await db.SysUsers.AsNoTracking().OrderBy(x => x.UserCode).ToListAsync();

    public async Task<(bool ok, string msg)> ChangePasswordAsync(ChangePasswordInput input)
    {
        var uc = (input.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            return (false, "ErrVinaContract.Sys_User_Update_InvalidUserCode: Mã người dùng trống!");
        var pwdNew = (input.PassNew ?? "").Trim();
        if (string.IsNullOrWhiteSpace(pwdNew))
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordNew: Mật khẩu mới trống!");
        if (pwdNew.Length < 6)
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordNew: Mật khẩu mới phải có ít nhất 6 ký tự!");
        var conf = (input.ConfPass ?? "").Trim();
        if (string.IsNullOrWhiteSpace(conf))
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordNew: Nhập lại khẩu mới trống!");
        if (!string.Equals(pwdNew, conf, StringComparison.Ordinal))
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordNew: Nhập lại mật khẩu mới không đúng, Vui lòng nhập lại!");

        var lower = uc.ToLowerInvariant();
        var user = await db.SysUsers.FirstOrDefaultAsync(x => x.UserCode.ToLower() == lower);
        if (user == null)
            return (false, $"ErrVinaContract.Sys_User_CheckDB_UserCodeNotFound: Mã người dùng '{uc}' không có trong hệ thống!");

        user.UserPasswordHash = UserService.HashPassword(pwdNew);
        user.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Thay đổi mật khẩu thành công cho '{user.UserCode}'!");
    }

    public async Task<(bool ok, string msg)> ChangePasswordCheckOldAsync(ChangePasswordInput input)
    {
        var uc = (input.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            return (false, "ErrVinaContract.Sys_User_Update_InvalidUserCode: Mã người dùng trống!");

        var lower = uc.ToLowerInvariant();
        var user = await db.SysUsers.FirstOrDefaultAsync(x => x.UserCode.ToLower() == lower);
        if (user == null)
            return (false, $"ErrVinaContract.Sys_User_CheckDB_UserCodeNotFound: Mã người dùng '{uc}' không có trong hệ thống!");

        var oldPwd = (input.PassOld ?? "").Trim();
        if (string.IsNullOrWhiteSpace(oldPwd) || !ContractActorAuth.VerifyPassword(oldPwd, user.UserPasswordHash))
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordOld: Mật khẩu cũ không đúng!");

        var pwdNew = (input.PassNew ?? "").Trim();
        if (string.IsNullOrWhiteSpace(pwdNew) || pwdNew.Length < 6)
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordNew: Mật khẩu mới phải có ít nhất 6 ký tự!");
        var conf = (input.ConfPass ?? "").Trim();
        if (!string.Equals(pwdNew, conf, StringComparison.Ordinal))
            return (false, "ErrVinaContract.Sys_User_ChangePassword_InvalidPasswordNew: Nhập lại mật khẩu mới không đúng, Vui lòng nhập lại!");

        user.UserPasswordHash = UserService.HashPassword(pwdNew);
        user.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đổi mật khẩu thành công cho '{user.UserCode}'!");
    }

    // ── 4: Sys_User StopService ─────────────────────────────────────────
    public async Task<StopServicePageVm> GetStopServicePageAsync(string? userCode = null)
    {
        var users = await db.SysUsers.AsNoTracking().OrderBy(x => x.UserCode).ToListAsync();
        var selectedCode = string.IsNullOrWhiteSpace(userCode)
            ? (users.FirstOrDefault()?.UserCode ?? "admin@vinacore.vn")
            : userCode.Trim();
        var selectedUser = users.FirstOrDefault(x => x.UserCode.Equals(selectedCode, StringComparison.OrdinalIgnoreCase));
        var requests = await db.SysUserStopServices.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        var draft = requests.FirstOrDefault(x => x.UserCode.Equals(selectedCode, StringComparison.OrdinalIgnoreCase) && x.RequestStatus == "DRAFT");

        return new StopServicePageVm
        {
            SelectedUserCode = selectedCode,
            SelectedUser = selectedUser,
            Users = users,
            Requests = requests,
            CurrentDraft = draft,
            ReasonCatalog = StopReasonLabels.ToDictionary(k => k.Key, v => v.Value)
        };
    }

    public async Task<SysUserStopService?> GetStopServiceByIdAsync(int id)
        => await db.SysUserStopServices.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

    private static (bool ok, string msg) ValidateStopReason(string? reason, string? details)
    {
        var r = (reason ?? "").Trim();
        if (!StopReasonLabels.ContainsKey(r))
            return (false, $"ErrVinaContract.Sys_User_Update: Lý do ngừng dịch vụ '{reason}' không hợp lệ (chỉ chấp nhận 1..4).");
        if (r == "4" && string.IsNullOrWhiteSpace(details))
            return (false, "ErrVinaContract.Sys_User_Update: Khi chọn lý do '4' (Lý do khác), bắt buộc nhập chi tiết lý do.");
        return (true, "");
    }

    public async Task<(bool ok, string msg, SysUserStopService? data)> SaveStopServiceDraftAsync(StopServiceInput input)
    {
        var uc = (input.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            return (false, "ErrVinaContract.Sys_User_Update_InvalidUserCode: Mã người dùng không được trống!", null);

        var (validReason, reasonMsg) = ValidateStopReason(input.ServiceStopReason, input.ServiceStopDetails);
        if (!validReason) return (false, reasonMsg, null);

        var lower = uc.ToLowerInvariant();
        var user = await db.SysUsers.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode.ToLower() == lower);
        if (user == null)
            return (false, $"ErrVinaContract.Sys_User_CheckDB_UserCodeNotFound: Không tìm thấy người dùng '{uc}'.", null);

        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var draft = await db.SysUserStopServices
            .FirstOrDefaultAsync(x => x.UserCode.ToLower() == lower && x.RequestStatus == "DRAFT");

        if (draft == null)
        {
            draft = new SysUserStopService
            {
                UserCode = user.UserCode,
                MST = user.MST,
                UserName = user.UserName,
                ServiceStopReason = input.ServiceStopReason.Trim(),
                ServiceStopDetails = string.IsNullOrWhiteSpace(input.ServiceStopDetails) ? null : input.ServiceStopDetails.Trim(),
                RequestStatus = "DRAFT",
                SignData = input.SignData?.Trim(),
                Remark = input.Remark?.Trim(),
                CreateBy = actor,
                CreatedAt = now,
                LogLUBy = actor,
                LogLUDTimeUTC = now
            };
            db.SysUserStopServices.Add(draft);
        }
        else
        {
            draft.ServiceStopReason = input.ServiceStopReason.Trim();
            draft.ServiceStopDetails = string.IsNullOrWhiteSpace(input.ServiceStopDetails) ? null : input.ServiceStopDetails.Trim();
            if (input.SignData != null) draft.SignData = input.SignData.Trim();
            if (input.Remark != null) draft.Remark = input.Remark.Trim();
            draft.LogLUBy = actor;
            draft.LogLUDTimeUTC = now;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã lưu nháp yêu cầu ngừng dịch vụ cho '{user.UserCode}'.", draft);
    }

    public async Task<(bool ok, string msg, SysUserStopService? data)> SubmitStopServiceAsync(StopServiceInput input)
    {
        var uc = (input.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            return (false, "ErrVinaContract.Sys_User_Update_InvalidUserCode: Mã người dùng không được trống!", null);

        var (validReason, reasonMsg) = ValidateStopReason(input.ServiceStopReason, input.ServiceStopDetails);
        if (!validReason) return (false, reasonMsg, null);

        var lower = uc.ToLowerInvariant();
        var user = await db.SysUsers.FirstOrDefaultAsync(x => x.UserCode.ToLower() == lower);
        if (user == null)
            return (false, $"ErrVinaContract.Sys_User_CheckDB_UserCodeNotFound: Không tìm thấy người dùng '{uc}'.", null);

        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var req = await db.SysUserStopServices
            .FirstOrDefaultAsync(x => x.UserCode.ToLower() == lower && x.RequestStatus == "DRAFT");

        if (req == null)
        {
            req = new SysUserStopService
            {
                UserCode = user.UserCode,
                MST = user.MST,
                UserName = user.UserName,
                CreateBy = actor,
                CreatedAt = now
            };
            db.SysUserStopServices.Add(req);
        }

        req.ServiceStopReason = input.ServiceStopReason.Trim();
        req.ServiceStopDetails = string.IsNullOrWhiteSpace(input.ServiceStopDetails) ? null : input.ServiceStopDetails.Trim();
        req.SignData = string.IsNullOrWhiteSpace(input.SignData) ? $"SIGNED_BY_{actor}_{now:yyyyMMddHHmmss}" : input.SignData.Trim();
        if (input.Remark != null) req.Remark = input.Remark.Trim();
        req.RequestStatus = "SUBMITTED";
        req.SignedBy = actor;
        req.SignedAt = now;
        req.SubmittedAt = now;
        req.LogLUBy = actor;
        req.LogLUDTimeUTC = now;

        // Ngừng hiệu lực tài khoản người dùng tương ứng
        user.FlagActive = false;
        user.LUBy = actor;
        user.UpdatedAt = now;

        await db.SaveChangesAsync();
        return (true, $"Đã xác nhận ngừng dịch vụ cho '{user.UserCode}' ({StopReasonLabels[req.ServiceStopReason]}).", req);
    }

    public async Task<(bool ok, string msg, SysUserStopService? data)> PatchStopServiceAsync(int id, StopServicePatchInput input)
    {
        var req = await db.SysUserStopServices.FirstOrDefaultAsync(x => x.Id == id);
        if (req == null) return (false, $"Không tìm thấy yêu cầu ngừng dịch vụ #{id}.", null);

        var targetReason = input.ServiceStopReason != null ? input.ServiceStopReason.Trim() : req.ServiceStopReason;
        var targetDetails = input.ServiceStopDetails != null ? input.ServiceStopDetails.Trim() : req.ServiceStopDetails;
        var (validReason, reasonMsg) = ValidateStopReason(targetReason, targetDetails);
        if (!validReason) return (false, reasonMsg, null);

        req.ServiceStopReason = targetReason;
        if (input.ServiceStopDetails != null) req.ServiceStopDetails = string.IsNullOrWhiteSpace(input.ServiceStopDetails) ? null : input.ServiceStopDetails.Trim();
        if (input.SignData != null) req.SignData = input.SignData.Trim();
        if (input.Remark != null) req.Remark = input.Remark.Trim();
        req.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "api" : input.Actor.Trim();
        req.LogLUDTimeUTC = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật yêu cầu ngừng dịch vụ #{id}.", req);
    }

    // ── 5-6: DashboardSummary & DashboardLicense ────────────────────────
    public async Task<DashboardWave3Vm> GetDashboardAsync(string? mst = null, string? userCode = null)
    {
        var today = DateTime.UtcNow.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);
        var weekEnd = weekStart.AddDays(7);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var yearStart = new DateTime(today.Year, 1, 1);
        var yearEnd = yearStart.AddYears(1);

        var contracts = await db.Contracts
            .Include(c => c.Parties)
            .AsNoTracking()
            .ToListAsync();

        var licensesQ = db.InvoiceLicenses.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            licensesQ = licensesQ.Where(x => x.MST == m);
        }
        var licenses = await licensesQ.AsNoTracking().OrderBy(x => x.MST).ToListAsync();

        // Đồng bộ công thức khớp V10 Biz/Report.cs:439,468,486:
        // TotalQtyUsed = COUNT(Status != Draft/Pending) (đã bao gồm Cancelled);
        // Invoice_license.QtyRemain = TotalQtyIssued - TotalQtyUsed;
        // Rpt_ContractForDashboard.QtyRemain = TotalQty - TotalQtyUsed (tránh trừ đúp TotalQtyCancel)
        decimal liveUsed = contracts.Count(c => c.Status != ContractStatus.Draft);
        decimal liveCancel = contracts.Count(c => c.Status == ContractStatus.Cancelled);
        foreach (var lic in licenses)
        {
            if (lic.TotalQtyUsed == 0 && liveUsed > 0) lic.TotalQtyUsed = liveUsed;
            if (lic.TotalQtyCancel == 0 && liveCancel > 0) lic.TotalQtyCancel = liveCancel;
            lic.QtyRemain = Math.Max(0m, lic.TotalQtyIssued - lic.TotalQtyUsed);
        }

        var effMst = !string.IsNullOrWhiteSpace(mst) ? mst.Trim() : (licenses.FirstOrDefault()?.MST ?? "0100112233");
        decimal sumIssued = licenses.Sum(x => x.TotalQtyIssued);
        decimal sumPurchased = licenses.Sum(x => x.TotalQty);
        decimal sumUsed = licenses.Sum(x => x.TotalQtyUsed);
        decimal sumCancel = licenses.Sum(x => x.TotalQtyCancel);
        decimal sumRemain = Math.Max(0m, sumPurchased - sumUsed);

        var createDay = contracts.Where(c => c.CreatedAt.Date == today).ToList();
        var pending = contracts.Where(c => c.Status is ContractStatus.Draft or ContractStatus.Sent or ContractStatus.PartiallySigned).ToList();
        var activeContracts = contracts.Where(c => c.Status is ContractStatus.Sent or ContractStatus.PartiallySigned or ContractStatus.Completed).ToList();
        var inDay = activeContracts.Where(c => (c.ContractDate ?? c.CreatedAt).Date == today).ToList();
        var inWeek = activeContracts.Where(c => (c.ContractDate ?? c.CreatedAt).Date >= weekStart && (c.ContractDate ?? c.CreatedAt).Date < weekEnd).ToList();
        var inMonth = activeContracts.Where(c => (c.ContractDate ?? c.CreatedAt).Date >= monthStart && (c.ContractDate ?? c.CreatedAt).Date < monthEnd).ToList();
        var inYear = activeContracts.Where(c => (c.ContractDate ?? c.CreatedAt).Date >= yearStart && (c.ContractDate ?? c.CreatedAt).Date < yearEnd).ToList();

        static decimal SumVal(List<Contract> list) => list.Sum(c => c.ValExchange > 0 ? c.ValExchange : c.Value);

        var rows = new List<RptContractForDashboard>
        {
            new() { MST = effMst, ReportType = "ContractCreateDate", TotalQtyContract = createDay.Count, TotalValExchange = SumVal(createDay), TotalQty = sumPurchased, TotalQtyIssued = sumIssued, TotalQtyUsed = sumUsed, TotalQtyCancel = sumCancel, QtyRemain = sumRemain },
            new() { MST = effMst, ReportType = "ContractPending", TotalQtyContract = pending.Count, TotalValExchange = SumVal(pending), TotalQty = sumPurchased, TotalQtyIssued = sumIssued, TotalQtyUsed = sumUsed, TotalQtyCancel = sumCancel, QtyRemain = sumRemain },
            new() { MST = effMst, ReportType = "ContractDateInDay", TotalQtyContract = inDay.Count, TotalValExchange = SumVal(inDay), TotalQty = sumPurchased, TotalQtyIssued = sumIssued, TotalQtyUsed = sumUsed, TotalQtyCancel = sumCancel, QtyRemain = sumRemain },
            new() { MST = effMst, ReportType = "ContractDateInWeek", TotalQtyContract = inWeek.Count, TotalValExchange = SumVal(inWeek), TotalQty = sumPurchased, TotalQtyIssued = sumIssued, TotalQtyUsed = sumUsed, TotalQtyCancel = sumCancel, QtyRemain = sumRemain },
            new() { MST = effMst, ReportType = "ContractDateInMonth", TotalQtyContract = inMonth.Count, TotalValExchange = SumVal(inMonth), TotalQty = sumPurchased, TotalQtyIssued = sumIssued, TotalQtyUsed = sumUsed, TotalQtyCancel = sumCancel, QtyRemain = sumRemain },
            new() { MST = effMst, ReportType = "ContractDateInYear", TotalQtyContract = inYear.Count, TotalValExchange = SumVal(inYear), TotalQty = sumPurchased, TotalQtyIssued = sumIssued, TotalQtyUsed = sumUsed, TotalQtyCancel = sumCancel, QtyRemain = sumRemain },
        };

        decimal pendingForUser = 0;
        decimal pendingForOther = 0;
        foreach (var c in contracts.Where(c => c.Status is ContractStatus.Sent or ContractStatus.PartiallySigned))
        {
            var unsigned = c.Parties.Where(p => !p.SignedAt.HasValue && p.UserSignStatus != "CONFIRMED").ToList();
            if (!string.IsNullOrWhiteSpace(userCode) && unsigned.Any(p => string.Equals(p.Email, userCode, StringComparison.OrdinalIgnoreCase)))
                pendingForUser++;
            else if (unsigned.Count > 0)
                pendingForOther++;
        }

        return new DashboardWave3Vm
        {
            MST = effMst,
            Today = today.ToString("yyyy-MM-dd"),
            SummaryRows = rows,
            Licenses = licenses,
            ContractCreateDate = createDay.Count,
            ContractPending = pending.Count,
            ContractDateInDay = inDay.Count,
            ValInDay = SumVal(inDay),
            ContractDateInWeek = inWeek.Count,
            ValInWeek = SumVal(inWeek),
            ContractDateInMonth = inMonth.Count,
            ValInMonth = SumVal(inMonth),
            ContractDateInYear = inYear.Count,
            ValInYear = SumVal(inYear),
            ContractCreatePending = contracts.Count(c => c.Status is ContractStatus.Sent or ContractStatus.PartiallySigned),
            PendingForUser = pendingForUser,
            PendingForOther = pendingForOther
        };
    }

    public async Task<(bool ok, string msg, InvoiceLicense? data)> UpsertLicenseAsync(InvoiceLicenseInput input)
    {
        var mst = (input.MST ?? "").Trim();
        if (string.IsNullOrWhiteSpace(mst))
            return (false, "Mã số thuế (MST) là bắt buộc.", null);
        if (input.TotalQty < 0 || input.TotalQtyIssued < 0)
            return (false, "Số lượng license không được âm.", null);

        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "api" : input.Actor.Trim();
        var row = await db.InvoiceLicenses.FirstOrDefaultAsync(x => x.MST == mst);
        if (row == null)
        {
            row = new InvoiceLicense { MST = mst };
            db.InvoiceLicenses.Add(row);
        }

        row.NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? (row.NetworkID ?? "NET01") : input.NetworkID.Trim();
        row.PackageId = input.PackageId?.Trim() ?? row.PackageId;
        row.TotalQty = input.TotalQty;
        row.TotalQtyIssued = input.TotalQtyIssued;
        row.TotalQtyUsed = input.TotalQtyUsed ?? row.TotalQtyUsed;
        row.TotalQtyCancel = input.TotalQtyCancel ?? row.TotalQtyCancel;
        row.Qty = input.TotalQtyIssued;
        row.QtyRemain = Math.Max(0m, row.TotalQtyIssued - row.TotalQtyUsed);
        if (input.StartDate.HasValue) row.StartDate = input.StartDate.Value;
        if (input.EndDate.HasValue) row.EndDate = input.EndDate.Value;
        if (input.LicStatus != null) row.LicStatus = input.LicStatus.Trim();
        row.FlagActive = input.FlagActive;
        row.LogLUDTimeUTC = now;
        row.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã lưu cấu hình license cho MST '{mst}'.", row);
    }

    public async Task<(bool ok, string msg, InvoiceLicense? data)> PatchLicenseAsync(string mst, InvoiceLicensePatchInput input)
    {
        var m = (mst ?? "").Trim();
        var row = await db.InvoiceLicenses.FirstOrDefaultAsync(x => x.MST == m);
        if (row == null) return (false, $"Không tìm thấy license MST '{mst}'.", null);

        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.PackageId != null) row.PackageId = input.PackageId.Trim();
        if (input.TotalQty.HasValue)
        {
            if (input.TotalQty.Value < 0) return (false, "TotalQty không được âm.", null);
            row.TotalQty = input.TotalQty.Value;
        }
        if (input.TotalQtyIssued.HasValue)
        {
            if (input.TotalQtyIssued.Value < 0) return (false, "TotalQtyIssued không được âm.", null);
            row.TotalQtyIssued = input.TotalQtyIssued.Value;
            row.Qty = row.TotalQtyIssued;
        }
        if (input.TotalQtyUsed.HasValue) row.TotalQtyUsed = Math.Max(0m, input.TotalQtyUsed.Value);
        if (input.TotalQtyCancel.HasValue) row.TotalQtyCancel = Math.Max(0m, input.TotalQtyCancel.Value);
        if (input.StartDate.HasValue) row.StartDate = input.StartDate.Value;
        if (input.EndDate.HasValue) row.EndDate = input.EndDate.Value;
        if (input.LicStatus != null) row.LicStatus = input.LicStatus.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;

        row.QtyRemain = Math.Max(0m, row.TotalQtyIssued - row.TotalQtyUsed);
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "api" : input.Actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật license MST '{m}'.", row);
    }

    // ── 7: Notification/Setting ─────────────────────────────────────────
    public async Task<NotificationSettingPageVm> GetNotificationSettingAsync(string? userCode = null)
    {
        var uc = string.IsNullOrWhiteSpace(userCode) ? "admin@vinacore.vn" : userCode.Trim();
        var rec = await db.NotificationSettings
            .Include(x => x.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserCode == uc)
            ?? await db.NotificationSettings.Include(x => x.Items).AsNoTracking().FirstOrDefaultAsync()
            ?? new NotificationSettingRecord { UserCode = uc, NetworkId = "NET01", Sound = true, Popup = true };

        var filtered = rec.Items
            .Where(it => !string.IsNullOrWhiteSpace(it.SolutionCode) && !ExcludedNotifySolutions.Contains(it.SolutionCode))
            .GroupBy(it => it.SolutionCode, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(it => it.SolutionCode)
            .ToList();

        return new NotificationSettingPageVm
        {
            Setting = rec,
            SystemItems = filtered.Where(it => string.Equals(it.SolutionCode, "System", StringComparison.OrdinalIgnoreCase)).ToList(),
            SolutionItems = filtered.Where(it => !string.Equals(it.SolutionCode, "System", StringComparison.OrdinalIgnoreCase)).ToList()
        };
    }

    public async Task<(bool ok, string msg, NotificationSettingPageVm data)> SaveNotificationSettingAsync(NotificationSettingSaveInput input, bool partial = false)
    {
        var uc = string.IsNullOrWhiteSpace(input.UserCode) ? "admin@vinacore.vn" : input.UserCode.Trim();
        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        var rec = await db.NotificationSettings.Include(x => x.Items).FirstOrDefaultAsync(x => x.UserCode == uc);
        if (rec == null)
        {
            rec = new NotificationSettingRecord
            {
                UserId = 1001,
                UserCode = uc,
                NetworkId = input.NetworkId?.Trim() ?? "NET01",
                Sound = input.Sound ?? true,
                Popup = input.Popup ?? true,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.NotificationSettings.Add(rec);
            await db.SaveChangesAsync();
        }
        else
        {
            if (input.Sound.HasValue) rec.Sound = input.Sound.Value;
            else if (!partial) rec.Sound = false;
            if (input.Popup.HasValue) rec.Popup = input.Popup.Value;
            else if (!partial) rec.Popup = false;
            if (input.NetworkId != null) rec.NetworkId = input.NetworkId.Trim();
            rec.LogLUDTimeUTC = now;
            rec.LogLUBy = actor;
        }

        if (input.Items != null)
        {
            var existingByCode = rec.Items.ToDictionary(x => x.SolutionCode, StringComparer.OrdinalIgnoreCase);
            foreach (var item in input.Items)
            {
                var sc = (item.SolutionCode ?? "").Trim();
                if (string.IsNullOrWhiteSpace(sc) || ExcludedNotifySolutions.Contains(sc)) continue;

                if (existingByCode.TryGetValue(sc, out var ex))
                {
                    if (item.SolutionName != null) ex.SolutionName = item.SolutionName.Trim();
                    if (item.TypeCode != null) ex.TypeCode = item.TypeCode.Trim();
                    if (item.Description != null) ex.Description = item.Description.Trim();
                    if (item.Enable.HasValue) ex.Enable = item.Enable.Value;
                    ex.LogLUDTimeUTC = now;
                    ex.LogLUBy = actor;
                }
                else
                {
                    rec.Items.Add(new NotificationSettingItemRecord
                    {
                        UserCode = rec.UserCode,
                        SolutionCode = sc,
                        SolutionName = string.IsNullOrWhiteSpace(item.SolutionName) ? sc : item.SolutionName.Trim(),
                        TypeCode = item.TypeCode?.Trim(),
                        Description = item.Description?.Trim(),
                        Enable = item.Enable ?? true,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }
        }

        await db.SaveChangesAsync();
        return (true, "Cập nhật cấu hình thông báo thành công.", await GetNotificationSettingAsync(rec.UserCode));
    }

    // ── 8: Mst_Product/SearchProduct ────────────────────────────────────
    public async Task<ProductPopupSearchVm> SearchProductsPopupAsync(ProductPopupSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var q = db.Products
            .Include(x => x.Attributes)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ProductCodeUserName))
        {
            var pat = $"%{EscapeLike(filter.ProductCodeUserName.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.ProductCodeUser, pat, "\\")
                          || EF.Functions.Like(x.ProductName, pat, "\\")
                          || EF.Functions.Like(x.ProductCode, pat, "\\"));
        }

        if (!string.IsNullOrWhiteSpace(filter.ProductGrpCode))
        {
            var grp = filter.ProductGrpCode.Trim();
            q = q.Where(x => x.ProductGrpCode == grp);
        }

        var types = new List<string>();
        if (filter.CkbProduct) types.Add("PRODUCT");
        if (filter.CkbServices) types.Add("SERVICE");
        if (filter.CkbCombo) types.Add("COMBO");
        if (types.Count > 0)
            q = q.Where(x => types.Contains(x.ProductType));
        else if (!filter.FlagActive.HasValue)
            q = q.Where(x => x.FlagActive); // Khớp Mst_ProductController.cs:1263

        if (filter.FlagActive.HasValue)
            q = q.Where(x => x.FlagActive == filter.FlagActive.Value);

        if (!string.IsNullOrWhiteSpace(filter.AttributeCode) && !string.IsNullOrWhiteSpace(filter.AttributeValue))
        {
            var ac = filter.AttributeCode.Trim();
            var avPat = $"%{EscapeLike(filter.AttributeValue.Trim())}%";
            q = q.Where(x => x.Attributes.Any(a => a.AttributeCode == ac && EF.Functions.Like(a.AttributeValue, avPat, "\\")));
        }
        else if (!string.IsNullOrWhiteSpace(filter.AttributeValue))
        {
            var avPat = $"%{EscapeLike(filter.AttributeValue.Trim())}%";
            q = q.Where(x => x.Attributes.Any(a => EF.Functions.Like(a.AttributeValue, avPat, "\\")));
        }

        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.ProductCodeUser).Skip(page * pageSize).Take(pageSize).ToListAsync();

        var groups = await db.ProductGroups.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.ProductGrpCode).ToListAsync();
        var attrs = await db.ProductAttributes.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.AttributeCode).ToListAsync();

        return new ProductPopupSearchVm
        {
            Filter = filter,
            Result = new PagedResult<Product>(items, total, page, pageSize),
            ProductGroups = groups,
            Attributes = attrs
        };
    }

    // ── 9: Mst_Product/BindDataOrd_Ord_OrderPO ──────────────────────────
    public async Task<OrderPOPageVm> SearchOrderPOsAsync(string? keyword, string? ordStatus, int page = 0, int pageSize = 20)
    {
        page = Math.Max(0, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = db.OrdOrderPOs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.OrderPONo, pat, "\\")
                          || (x.AreaName != null && EF.Functions.Like(x.AreaName, pat, "\\"))
                          || (x.mdls_DealerSubName != null && EF.Functions.Like(x.mdls_DealerSubName, pat, "\\"))
                          || (x.DealerCode != null && EF.Functions.Like(x.DealerCode, pat, "\\"))
                          || (x.ProductName != null && EF.Functions.Like(x.ProductName, pat, "\\")));
        }
        if (!string.IsNullOrWhiteSpace(ordStatus))
        {
            var st = NormCode(ordStatus);
            q = q.Where(x => x.OrdStatus == st);
        }

        var allFiltered = await q.AsNoTracking().OrderByDescending(x => x.OrderDate).ThenBy(x => x.OrderPONo).ToListAsync();
        var pagedItems = allFiltered.Skip(page * pageSize).Take(pageSize).ToList();

        return new OrderPOPageVm
        {
            Keyword = keyword ?? "",
            OrdStatus = ordStatus ?? "",
            Page = new PagedResult<OrdOrderPO>(pagedItems, allFiltered.Count, page, pageSize),
            SumTotalValOrdActual = allFiltered.Sum(x => Math.Round(x.TotalValOrdActual)),
            SumTotalValDiscountActual = allFiltered.Sum(x => Math.Round(x.TotalValDiscountActual)),
            SumTotalPriceAfterDiscount = allFiltered.Sum(x => Math.Round(x.TotalPriceAfterDiscount)),
            SumTotalValPaid = allFiltered.Sum(x => Math.Round(x.TotalValPaid)),
            SumTotalValRemain = allFiltered.Sum(x => Math.Round(x.TotalValRemain))
        };
    }

    public async Task<OrdOrderPO?> GetOrderPOAsync(string orderPoNo)
    {
        var k = NormCode(orderPoNo);
        return await db.OrdOrderPOs.AsNoTracking().FirstOrDefaultAsync(x => x.OrderPONo == k);
    }

    public async Task<(bool ok, string msg, OrdOrderPO? data)> CreateOrderPOAsync(OrdOrderPOInput input)
    {
        var poNo = NormCode(input.OrderPONo);
        if (string.IsNullOrWhiteSpace(poNo))
            return (false, "Số đơn hàng (OrderPONo) không được trống.", null);
        if (await db.OrdOrderPOs.AnyAsync(x => x.OrderPONo == poNo))
            return (false, $"Số đơn hàng '{poNo}' đã tồn tại.", null);

        var status = string.IsNullOrWhiteSpace(input.OrdStatus) ? "PENDING" : NormCode(input.OrdStatus);
        if (!ValidOrderStatuses.Contains(status))
            return (false, $"Trạng thái đơn hàng '{status}' không hợp lệ (PENDING/APPROVE/DELIVERY/FINISH/CANCEL).", null);

        var afterDiscount = input.TotalValOrdActual - input.TotalValDiscountActual;
        var remain = Math.Round(afterDiscount - input.TotalValPaid, 0, MidpointRounding.AwayFromZero);
        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        var row = new OrdOrderPO
        {
            OrderPONo = poNo,
            AreaCode = input.AreaCode?.Trim(),
            AreaName = input.AreaName?.Trim(),
            DealerCode = input.DealerCode?.Trim(),
            mdls_DealerSubName = input.mdls_DealerSubName?.Trim(),
            CustomerCode = input.CustomerCode?.Trim(),
            ProductCode = input.ProductCode?.Trim(),
            ProductName = input.ProductName?.Trim(),
            TotalValOrdActual = input.TotalValOrdActual,
            TotalValDiscountActual = input.TotalValDiscountActual,
            TotalPriceAfterDiscount = afterDiscount,
            TotalValPaid = input.TotalValPaid,
            TotalValRemain = remain,
            OrdStatus = status,
            OrderDate = input.OrderDate ?? now,
            Remark = input.Remark?.Trim(),
            CreateBy = actor,
            CreatedAt = now
        };
        db.OrdOrderPOs.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo đơn hàng '{poNo}'.", row);
    }

    public async Task<(bool ok, string msg, OrdOrderPO? data)> UpdateOrderPOAsync(string orderPoNo, OrdOrderPOPatchInput input)
    {
        var k = NormCode(orderPoNo);
        var row = await db.OrdOrderPOs.FirstOrDefaultAsync(x => x.OrderPONo == k);
        if (row == null) return (false, $"Không tìm thấy đơn hàng '{orderPoNo}'.", null);

        if (input.OrdStatus != null)
        {
            var st = NormCode(input.OrdStatus);
            if (!ValidOrderStatuses.Contains(st))
                return (false, $"Trạng thái đơn hàng '{st}' không hợp lệ.", null);
            row.OrdStatus = st;
        }
        if (input.AreaCode != null) row.AreaCode = input.AreaCode.Trim();
        if (input.AreaName != null) row.AreaName = input.AreaName.Trim();
        if (input.DealerCode != null) row.DealerCode = input.DealerCode.Trim();
        if (input.mdls_DealerSubName != null) row.mdls_DealerSubName = input.mdls_DealerSubName.Trim();
        if (input.CustomerCode != null) row.CustomerCode = input.CustomerCode.Trim();
        if (input.ProductCode != null) row.ProductCode = input.ProductCode.Trim();
        if (input.ProductName != null) row.ProductName = input.ProductName.Trim();
        if (input.TotalValOrdActual.HasValue) row.TotalValOrdActual = input.TotalValOrdActual.Value;
        if (input.TotalValDiscountActual.HasValue) row.TotalValDiscountActual = input.TotalValDiscountActual.Value;
        if (input.TotalValPaid.HasValue) row.TotalValPaid = input.TotalValPaid.Value;
        if (input.Remark != null) row.Remark = input.Remark.Trim();

        row.TotalPriceAfterDiscount = row.TotalValOrdActual - row.TotalValDiscountActual;
        row.TotalValRemain = Math.Round(row.TotalPriceAfterDiscount - row.TotalValPaid, 0, MidpointRounding.AwayFromZero);
        row.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật đơn hàng '{k}'.", row);
    }

    public async Task<(bool ok, string msg, OrdOrderPO? data)> ApproveOrderPOAsync(string orderPoNo, string actor = "web")
    {
        var k = NormCode(orderPoNo);
        var row = await db.OrdOrderPOs.FirstOrDefaultAsync(x => x.OrderPONo == k);
        if (row == null) return (false, $"Không tìm thấy đơn hàng '{orderPoNo}'.", null);
        if (row.OrdStatus is "APPROVE" or "CANCEL")
            return (false, $"Đơn hàng '{k}' đang ở trạng thái '{row.OrdStatus}', không thể duyệt.", null);

        row.OrdStatus = "APPROVE";
        row.ApprovedBy = actor;
        row.ApprovedDTimeUTC = DateTime.UtcNow;
        row.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã duyệt đơn hàng '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteOrderPOAsync(string orderPoNo)
    {
        var k = NormCode(orderPoNo);
        var row = await db.OrdOrderPOs.FirstOrDefaultAsync(x => x.OrderPONo == k);
        if (row == null) return (false, $"Không tìm thấy đơn hàng '{orderPoNo}'.");
        db.OrdOrderPOs.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa đơn hàng '{k}'.");
    }

    public async Task<byte[]> ExportOrderPOsCsvAsync(string? keyword, string? ordStatus)
    {
        var vm = await SearchOrderPOsAsync(keyword, ordStatus, 0, 100);
        var sb = new StringBuilder();
        sb.AppendLine("OrderPONo,AreaName,DealerCode,DealerSubName,ProductCode,TotalValOrdActual,TotalValDiscountActual,TotalPriceAfterDiscount,TotalValPaid,TotalValRemain,OrdStatus");
        foreach (var r in vm.Page.Items)
        {
            sb.AppendLine(string.Join(",",
                CsvEsc(r.OrderPONo), CsvEsc(r.AreaName), CsvEsc(r.DealerCode), CsvEsc(r.mdls_DealerSubName),
                CsvEsc(r.ProductCode), r.TotalValOrdActual, r.TotalValDiscountActual, r.TotalPriceAfterDiscount,
                r.TotalValPaid, r.TotalValRemain, CsvEsc(r.OrdStatus)));
        }
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    // ── 10: Mst_Customer/BindDataZaloCustomerInfo ───────────────────────
    public async Task<ZaloCustomerPageVm> SearchZaloCustomersAsync(string? txtSearch)
    {
        var zaloCfg = await db.ChannelZaloConfigs.AsNoTracking().FirstOrDefaultAsync();
        var oaid = !string.IsNullOrWhiteSpace(zaloCfg?.ZaloOAID) ? zaloCfg.ZaloOAID : "284910384910";

        var q = db.ZaloCustomerInfos.AsNoTracking().Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(txtSearch))
        {
            var pat = $"%{EscapeLike(txtSearch.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.display_name, pat, "\\")
                          || EF.Functions.Like(x.user_id, pat, "\\")
                          || (x.PhoneNo != null && EF.Functions.Like(x.PhoneNo, pat, "\\")));
        }
        var users = await q.AsNoTracking().OrderBy(x => x.display_name).ToListAsync();
        var customers = await db.Customers.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerCode).ToListAsync();

        return new ZaloCustomerPageVm
        {
            TxtSearch = txtSearch ?? "",
            ZaloOAID = oaid,
            Users = users,
            Customers = customers
        };
    }

    public async Task<ZaloCustomerInfo?> GetZaloCustomerAsync(string userId)
    {
        var id = (userId ?? "").Trim();
        return await db.ZaloCustomerInfos.AsNoTracking().FirstOrDefaultAsync(x => x.user_id == id);
    }

    public async Task<(bool ok, string msg, ZaloCustomerInfo? data)> UpsertZaloCustomerAsync(ZaloCustomerInput input)
    {
        var uid = (input.user_id ?? "").Trim();
        var name = (input.display_name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(name))
            return (false, "user_id và display_name của Zalo là bắt buộc.", null);

        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var row = await db.ZaloCustomerInfos.FirstOrDefaultAsync(x => x.user_id == uid);
        if (row == null)
        {
            row = new ZaloCustomerInfo { user_id = uid };
            db.ZaloCustomerInfos.Add(row);
        }

        row.ZaloOAID = string.IsNullOrWhiteSpace(input.ZaloOAID) ? (string.IsNullOrEmpty(row.ZaloOAID) ? "284910384910" : row.ZaloOAID) : input.ZaloOAID.Trim();
        row.display_name = name;
        if (input.user_gender != null) row.user_gender = input.user_gender.Trim();
        if (input.user_id_by_app != null) row.user_id_by_app = input.user_id_by_app.Trim();
        if (input.avatar != null) row.avatar = input.avatar.Trim();
        if (input.PhoneNo != null) row.PhoneNo = input.PhoneNo.Trim();
        if (input.CustomerCodeSys != null) row.CustomerCodeSys = input.CustomerCodeSys.Trim();
        row.FlagActive = input.FlagActive;
        row.LogLUDTimeUTC = now;
        row.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã lưu thông tin Zalo user '{uid}'.", row);
    }

    public async Task<(bool ok, string msg, ZaloCustomerInfo? data)> PatchZaloCustomerAsync(string userId, ZaloCustomerPatchInput input)
    {
        var uid = (userId ?? "").Trim();
        var row = await db.ZaloCustomerInfos.FirstOrDefaultAsync(x => x.user_id == uid);
        if (row == null) return (false, $"Không tìm thấy Zalo user '{userId}'.", null);

        if (input.ZaloOAID != null) row.ZaloOAID = input.ZaloOAID.Trim();
        if (input.display_name != null) row.display_name = input.display_name.Trim();
        if (input.user_gender != null) row.user_gender = input.user_gender.Trim();
        if (input.user_id_by_app != null) row.user_id_by_app = input.user_id_by_app.Trim();
        if (input.avatar != null) row.avatar = input.avatar.Trim();
        if (input.PhoneNo != null) row.PhoneNo = input.PhoneNo.Trim();
        if (input.CustomerCodeSys != null) row.CustomerCodeSys = input.CustomerCodeSys.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "api" : input.Actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật Zalo user '{uid}'.", row);
    }

    public async Task<(bool ok, string msg, Customer? customer)> BindZaloUserToCustomerAsync(string customerCode, string zaloUserId, string actor = "web")
    {
        var cc = (customerCode ?? "").Trim();
        var zid = (zaloUserId ?? "").Trim();
        if (string.IsNullOrWhiteSpace(cc) || string.IsNullOrWhiteSpace(zid))
            return (false, "Mã khách hàng và ZaloUserID là bắt buộc.", null);

        var customer = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCode == cc || x.CustomerCodeSys == cc);
        if (customer == null)
            return (false, $"Không tìm thấy khách hàng '{customerCode}'.", null);

        var zaloUser = await db.ZaloCustomerInfos.FirstOrDefaultAsync(x => x.user_id == zid && x.FlagActive);
        if (zaloUser == null)
            return (false, $"Không tìm thấy Zalo user '{zaloUserId}'.", null);

        customer.ZaloUserID = zaloUser.user_id;
        customer.LUBy = actor;
        customer.UpdatedAt = DateTime.UtcNow;
        zaloUser.CustomerCodeSys = customer.CustomerCodeSys;
        zaloUser.LogLUDTimeUTC = DateTime.UtcNow;
        zaloUser.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã gán ZaloUserID '{zaloUser.user_id}' cho khách hàng '{customer.CustomerCode}'.", customer);
    }

    // ── 11-12: ESign CustomerSign & ShowModalPopupPartySign_QRCode ──────
    public async Task<CustomerSigningVm> GetCustomerSigningModelAsync(string? tokenOrContractCode)
    {
        ContractParty? party = null;
        Contract? contract = null;
        var key = (tokenOrContractCode ?? "").Trim();

        if (!string.IsNullOrWhiteSpace(key))
        {
            party = await db.Parties.IgnoreQueryFilters().AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserToken != null && p.UserToken == key);
            if (party != null)
            {
                contract = await db.Contracts.IgnoreQueryFilters()
                    .Include(c => c.Parties)
                    .Include(c => c.Elements)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == party.ContractId);
            }
            else
            {
                contract = await db.Contracts
                    .Include(c => c.Parties)
                    .Include(c => c.Elements)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == key);
                party = contract?.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB) ?? contract?.Parties.FirstOrDefault();
            }
        }
        else
        {
            contract = await db.Contracts
                .Include(c => c.Parties)
                .Include(c => c.Elements)
                .AsNoTracking()
                .OrderBy(c => c.Status == ContractStatus.Sent || c.Status == ContractStatus.PartiallySigned ? 0 : 1)
                .ThenBy(c => c.Id)
                .FirstOrDefaultAsync();
            party = contract?.Parties.FirstOrDefault(p => !p.SignedAt.HasValue && p.Role == PartyRole.PartyB)
                    ?? contract?.Parties.FirstOrDefault();
        }

        if (contract == null || party == null)
        {
            return new CustomerSigningVm
            {
                Status = Wave3SigningStatus.Canceled,
                ErrorMessage = string.IsNullOrWhiteSpace(key) ? "Chưa có hợp đồng để ký." : "Mã truy cập người ký không hợp lệ."
            };
        }

        var partyCode = party.PartyCode ?? $"PARTY_{party.Id}";
        var userCodeSign = party.Email ?? party.Name;
        var elements = contract.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id).ToList();
        var checkOtp = contract.FlagCheckOTP || elements.Any(e =>
            string.Equals(e.ElementType, "ELECTRONIC", StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(e.PartyCode) || string.Equals(e.PartyCode, partyCode, StringComparison.OrdinalIgnoreCase)));

        var status = Wave3SigningStatus.Pending;
        if (contract.Status == ContractStatus.Cancelled)
            status = Wave3SigningStatus.Canceled;
        else if (contract.Status == ContractStatus.Completed || contract.EffStatus == EffStatus.Finished)
            status = Wave3SigningStatus.Finished;
        else if (contract.Status == ContractStatus.Draft)
            status = Wave3SigningStatus.Waiting;
        else if (party.SignedAt.HasValue || string.Equals(party.UserSignStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase))
            status = Wave3SigningStatus.Signed;
        else if (contract.FlagCheckOrderSign)
        {
            var hasPreUnsigned = contract.Parties.Any(p =>
                (p.SignOrder < party.SignOrder || (p.SignOrder == party.SignOrder && p.Id < party.Id))
                && !p.SignedAt.HasValue
                && !string.Equals(p.UserSignStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase));
            if (hasPreUnsigned) status = Wave3SigningStatus.Waiting;
        }

        var latestOtp = await db.ContractVerifyOtps.AsNoTracking()
            .Where(o => o.ContractCode == contract.Code && o.FlagActive)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefaultAsync();

        return new CustomerSigningVm
        {
            Status = status,
            NetworkID = "NET01",
            OrgID = contract.OrgId.ToString(),
            MST = party.TaxCode ?? "0100112233",
            ContractTitle = contract.Title,
            ContractNo = contract.ContractNo ?? contract.Code,
            ContractCode = contract.Code,
            FileUrl = contract.ContractFilePath ?? $"/Contract/Detail/{contract.Id}",
            IsOrgCreate = party.FlagOrgCreate,
            UserCodeSysSign = userCodeSign,
            UserNameSign = party.Name,
            UserEmailSign = party.Email ?? "",
            UserPhoneSign = party.CustomerMobilePhone ?? "",
            PartyCode = partyCode,
            UserToken = party.UserToken ?? $"TK-{party.Id}",
            CheckOTP = checkOtp,
            ContractElementList = elements,
            Parties = contract.Parties.OrderBy(p => p.Id).ToList(),
            LatestOtp = latestOtp
        };
    }

    public async Task<PartyOtpModalVm> GetPartyOtpModalAsync(string? contractCode)
    {
        var contracts = await db.Contracts.Include(c => c.Parties).AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        var targetCode = string.IsNullOrWhiteSpace(contractCode)
            ? (contracts.FirstOrDefault()?.Code ?? "")
            : contractCode.Trim();

        var otps = await db.ContractVerifyOtps.AsNoTracking()
            .Where(o => string.IsNullOrEmpty(targetCode) || o.ContractCode == targetCode)
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();

        var targetContract = contracts.FirstOrDefault(c => c.Code == targetCode);
        var partyB = targetContract?.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB) ?? targetContract?.Parties.FirstOrDefault();

        return new PartyOtpModalVm
        {
            ContractCode = targetCode,
            UserCodeSign = partyB?.Email ?? partyB?.Name ?? "",
            PartyCode = partyB?.PartyCode ?? "",
            Contracts = contracts,
            Otps = otps,
            ActiveOtp = otps.FirstOrDefault(o => o.FlagActive && o.EndDate >= DateTime.UtcNow)
        };
    }

    public async Task<(bool ok, string msg, ContractVerifyOtp? data)> GeneratePartyOtpAsync(GeneratePartyOtpInput input)
    {
        var code = (input.ContractCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, "ErrVinaContract.Contract_ContractVerifyOtp_SaveX_InvalidTContractCode: Mã hợp đồng (ContractCode) là bắt buộc.", null);

        var contract = await db.Contracts.Include(c => c.Parties).FirstOrDefaultAsync(c => c.Code == code);
        if (contract == null)
            return (false, $"Không tìm thấy hợp đồng '{code}'.", null);

        var party = !string.IsNullOrWhiteSpace(input.PartyCode)
            ? contract.Parties.FirstOrDefault(p => string.Equals(p.PartyCode, input.PartyCode.Trim(), StringComparison.OrdinalIgnoreCase))
            : contract.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB) ?? contract.Parties.FirstOrDefault();

        var userSign = !string.IsNullOrWhiteSpace(input.UserCodeSign)
            ? input.UserCodeSign.Trim()
            : (party?.Email ?? party?.Name ?? "partner@corp.vn");
        var channel = string.IsNullOrWhiteSpace(input.ChannelType) ? "EMAIL" : NormCode(input.ChannelType);
        var recipient = !string.IsNullOrWhiteSpace(input.Recipient)
            ? input.Recipient.Trim()
            : (party?.Email ?? party?.CustomerMobilePhone ?? userSign);

        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        // Vô hiệu hóa OTP cũ cùng hợp đồng & người ký
        var oldOtps = await db.ContractVerifyOtps
            .Where(o => o.ContractCode == contract.Code && o.UserCodeSign == userSign && o.FlagActive)
            .ToListAsync();
        foreach (var o in oldOtps) o.FlagActive = false;

        var hexOtp = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
        var nextOtpId = (await db.ContractVerifyOtps.MaxAsync(x => (long?)x.OtpID) ?? 0) + 1;
        var otp = new ContractVerifyOtp
        {
            OtpID = nextOtpId,
            OtpCode = hexOtp,
            ContractCode = contract.Code,
            UserCodeSign = userSign,
            PartyCode = party?.PartyCode ?? input.PartyCode?.Trim(),
            ChannelType = channel,
            Recipient = recipient,
            QRCodePayload = $"QCONTRACT|OTP|{contract.Code}|{party?.UserToken ?? userSign}",
            CreatedDate = now,
            EndDate = now.AddMinutes(2),
            FlagActive = true,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.ContractVerifyOtps.Add(otp);

        db.ContractSendHists.Add(new ContractSendHist
        {
            ContractId = contract.Id,
            ContractCode = contract.Code,
            PartyCode = otp.PartyCode,
            UserToken = party?.UserToken,
            UserName = party?.Name ?? userSign,
            DTimeSend = DateTime.Now,
            ChannelType = channel,
            BulletinType = "OTP",
            InfoReceive = recipient,
            PartyName = party?.CustomerName ?? party?.Name,
            Remark = "Đã gửi mã OTP xác thực"
        });

        await db.SaveChangesAsync();
        return (true, $"Đã tạo và gửi mã OTP xác thực cho '{userSign}'.", otp);
    }

    public async Task<(bool ok, string msg, ContractVerifyOtp? data)> VerifyPartyOtpAsync(
        string contractCode, string? userCodeSign, string otpCode, string actor = "web")
    {
        var cc = (contractCode ?? "").Trim();
        var code = (otpCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(cc))
            return (false, "ErrVinaContract.Contract_ContractVerifyOtp_SaveX_InvalidTContractCode: Mã hợp đồng là bắt buộc.", null);
        if (string.IsNullOrWhiteSpace(code))
            return (false, "ErrVinaContract.Contract_Contract_PartySignX_OtpCodeNull: Mã OTP không được để trống.", null);

        var now = DateTime.UtcNow;
        var q = db.ContractVerifyOtps.IgnoreQueryFilters().Where(o => o.ContractCode == cc && o.FlagActive);
        if (!string.IsNullOrWhiteSpace(userCodeSign))
        {
            var u = userCodeSign.Trim();
            q = q.Where(o => o.UserCodeSign == u);
        }
        var activeOtp = await q.OrderByDescending(o => o.CreatedDate).FirstOrDefaultAsync();
        if (activeOtp == null)
            return (false, "ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode: Mã OTP không hợp lệ hoặc đã hết hạn.", null);

        if (activeOtp.EndDate < now)
        {
            activeOtp.FlagActive = false;
            activeOtp.LogLUDTimeUTC = now;
            await db.SaveChangesAsync();
            _otpFailedAttempts.TryRemove(activeOtp.Id, out _);
            return (false, "ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode: Mã OTP đã hết hạn. Vui lòng yêu cầu cấp mã mới.", null);
        }

        if (!string.Equals(activeOtp.OtpCode.Trim(), code, StringComparison.OrdinalIgnoreCase))
        {
            var failed = _otpFailedAttempts.AddOrUpdate(activeOtp.Id, 1, (_, prev) => prev + 1);
            if (failed >= MaxOtpFailedAttempts)
            {
                activeOtp.FlagActive = false;
                activeOtp.LogLUDTimeUTC = now;
                activeOtp.LogLUBy = "otp-locked";
                await db.SaveChangesAsync();
                _otpFailedAttempts.TryRemove(activeOtp.Id, out _);
                return (false, "ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode: Nhập sai mã OTP quá 5 lần. Mã OTP đã bị khóa, vui lòng yêu cầu mã mới.", null);
            }
            return (false, $"ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode: Mã OTP không chính xác (còn {MaxOtpFailedAttempts - failed} lần thử).", null);
        }

        _otpFailedAttempts.TryRemove(activeOtp.Id, out _);
        activeOtp.VerifiedAt = now;
        activeOtp.FlagActive = false;
        activeOtp.LogLUDTimeUTC = now;
        activeOtp.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Xác thực OTP thành công cho hợp đồng '{cc}'.", activeOtp);
    }

    public async Task<(bool ok, string msg, CustomerSigningVm data)> SubmitCustomerSignAsync(CustomerSignSubmitInput input)
    {
        var token = (input.UserToken ?? "").Trim();
        var code = (input.ContractCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(token))
            return (false, "Mã truy cập không hợp lệ.", await GetCustomerSigningModelAsync(code));

        var party = await db.Parties.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.UserToken != null && p.UserToken == token);
        if (party == null)
            return (false, "Mã truy cập người ký không hợp lệ.", await GetCustomerSigningModelAsync(code));

        var contract = await db.Contracts.IgnoreQueryFilters()
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .FirstOrDefaultAsync(c => c.Id == party.ContractId);
        if (contract == null || (!string.IsNullOrWhiteSpace(code) && !string.Equals(contract.Code, code, StringComparison.OrdinalIgnoreCase)))
            return (false, "Không tìm thấy hợp đồng phù hợp với mã truy cập.", await GetCustomerSigningModelAsync(token));

        if (contract.Status == ContractStatus.Draft)
            return (false, "Hợp đồng đang ở trạng thái Nháp (chưa duyệt/chưa gửi ký), không thể ký.", await GetCustomerSigningModelAsync(token));
        if (contract.Status == ContractStatus.Cancelled)
            return (false, "Hợp đồng đã bị hủy, không thể ký.", await GetCustomerSigningModelAsync(token));
        if (contract.EffStatus == EffStatus.Finished)
            return (false, "Hợp đồng đã kết thúc hiệu lực, không thể ký.", await GetCustomerSigningModelAsync(token));
        if (contract.Status == ContractStatus.Completed || party.SignedAt.HasValue)
            return (false, "Bên đối tác đã hoàn thành ký trước đó.", await GetCustomerSigningModelAsync(token));

        // Kiểm tra người kiểm tra nội bộ (ContractChecker) nếu hợp đồng có cấu hình bước kiểm tra
        var pendingCheckers = await db.ContractCheckers.IgnoreQueryFilters()
            .Where(x => x.ContractId == contract.Id && x.FlagActive && x.FlagChecker && !x.FlagCheck)
            .CountAsync();
        if (pendingCheckers > 0)
            return (false, "Hợp đồng chưa hoàn tất xác nhận của người kiểm tra, không thể ký.", await GetCustomerSigningModelAsync(token));

        // Bắt buộc kiểm tra AccessKey nếu bên ký có mã truy cập bảo mật
        if (!string.IsNullOrWhiteSpace(party.AccessKey))
        {
            var providedKey = (input.AccessKey ?? "").Trim();
            if (string.IsNullOrWhiteSpace(providedKey) || !string.Equals(providedKey, party.AccessKey.Trim(), StringComparison.Ordinal))
                return (false, "Mã bảo mật truy cập (AccessKey) không hợp lệ hoặc bị thiếu.", await GetCustomerSigningModelAsync(token));
        }

        // Tôn trọng quy tắc đối tác ký trước (FlagCreatePartnerSignFirst)
        if (contract.FlagCreatePartnerSignFirst && party.FlagOrgCreate)
        {
            var unsignedPartner = contract.Parties.FirstOrDefault(p => !p.FlagOrgCreate && !p.SignedAt.HasValue && !string.Equals(p.UserSignStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase));
            if (unsignedPartner != null)
                return (false, $"Hợp đồng yêu cầu đối tác '{unsignedPartner.Name}' ký trước đơn vị tạo.", await GetCustomerSigningModelAsync(token));
        }

        // Kiểm tra đúng thứ tự ký theo SignOrder (OrderNo)
        if (contract.FlagCheckOrderSign)
        {
            var hasPreUnsigned = contract.Parties.Any(p =>
                (p.SignOrder < party.SignOrder || (p.SignOrder == party.SignOrder && p.Id < party.Id))
                && !p.SignedAt.HasValue
                && !string.Equals(p.UserSignStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase));
            if (hasPreUnsigned)
                return (false, "Chưa đến lượt ký theo thứ tự quy định của hợp đồng.", await GetCustomerSigningModelAsync(token));
        }

        var partyCode = party.PartyCode ?? $"PARTY_{party.Id}";
        var needOtp = contract.FlagCheckOTP || contract.Elements.Any(e =>
            string.Equals(e.ElementType, "ELECTRONIC", StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(e.PartyCode) || string.Equals(e.PartyCode, partyCode, StringComparison.OrdinalIgnoreCase)));

        var actor = string.IsNullOrWhiteSpace(input.Actor) ? (party.Email ?? party.Name) : input.Actor.Trim();
        if (needOtp || !string.IsNullOrWhiteSpace(input.OtpCode))
        {
            var (otpOk, otpMsg, _) = await VerifyPartyOtpAsync(contract.Code, party.Email ?? party.Name, input.OtpCode ?? "", actor);
            if (!otpOk)
                return (false, otpMsg, await GetCustomerSigningModelAsync(token));
        }

        var now = DateTime.UtcNow;
        var certInfo = _signer.GetCertificateInfo();
        string sigValue;
        string certSubject;
        string certIssuer;
        string certSerial;
        if (needOtp)
        {
            var (sv, cs) = _signer.SignContract(contract.Id, contract.Title, contract.Body, $"{party.Name}|OTP");
            sigValue = sv;
            certSubject = cs;
            certIssuer = certInfo.Issuer;
            certSerial = certInfo.SerialNumber;
        }
        else
        {
            var (sv, cs) = _signer.SignContract(contract.Id, contract.Title, contract.Body, party.Name);
            sigValue = sv;
            certSubject = cs;
            certIssuer = certInfo.Issuer;
            certSerial = certInfo.SerialNumber;
        }

        party.HasSigned = true;
        party.SignedAt = now;
        party.UserSignStatus = "CONFIRMED";
        party.ContractPartyStatus = "CONFIRMED";

        string? cleanImg = null;
        if (!string.IsNullOrWhiteSpace(input.SignatureImageBase64) && input.SignatureImageBase64.Length <= 750_000)
        {
            var rawImg = input.SignatureImageBase64.Trim();
            cleanImg = rawImg.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)
                ? rawImg
                : "data:image/png;base64," + rawImg;
        }
        var normMode = (input.SignMode ?? "").Trim().ToUpperInvariant() is var sm && sm is "DRAW" or "TYPE" or "CKS"
            ? sm
            : (cleanImg != null ? "DRAW" : "CKS");
        var signerName = string.IsNullOrWhiteSpace(input.SignerDisplayName) ? party.Name : input.SignerDisplayName.Trim();

        party.SignDetailJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            signMode = normMode,
            signerName,
            signedAt = now,
            serialNumberCA = certSerial,
            certSubject,
            signatureImageBase64 = cleanImg
        });

        foreach (var el in contract.Elements.Where(e => string.IsNullOrWhiteSpace(e.PartyCode) || string.Equals(e.PartyCode, partyCode, StringComparison.OrdinalIgnoreCase)))
        {
            el.ElementSignStatus = "CONFIRMED";
            el.TimeOfSigning = now;
            el.ConfirmBy = signerName;
            el.SerialNumberCA = certSerial;
            if (cleanImg != null)
            {
                el.ElementImageSpec = cleanImg;
                el.ElementImageName ??= $"customer-sig-{party.Id}.png";
            }
            if (!string.IsNullOrWhiteSpace(input.SigningReason)) el.SigningReason = input.SigningReason.Trim();
        }

        db.Signatures.Add(new ContractSignature
        {
            OrgId = contract.OrgId,
            ContractId = contract.Id,
            PartyId = party.Id,
            Method = needOtp ? SignMethod.Otp : SignMethod.DigitalCertificate,
            SignerName = signerName,
            CertSubject = certSubject,
            CertIssuer = certIssuer,
            CertTaxCode = party.TaxCode,
            CertNotBefore = certInfo.NotBefore,
            CertNotAfter = certInfo.NotAfter,
            SignatureValue = sigValue,
            SerialNumberCA = certSerial,
            SigningReason = input.SigningReason?.Trim() ?? $"Chứng nhận {signerName} ký điện tử trên MiniContract.",
            SignType = string.IsNullOrWhiteSpace(input.SignType) ? (needOtp ? "ELECTRONIC" : "USBTOKEN") : NormCode(input.SignType),
            ElementType = needOtp ? "ELECTRONIC" : "DIGITAL",
            SignatureImageBase64 = cleanImg,
            SignMode = normMode,
            SignedAt = now
        });

        bool allSigned = contract.Parties.All(p => p.Id == party.Id || p.SignedAt.HasValue || string.Equals(p.UserSignStatus, "CONFIRMED", StringComparison.OrdinalIgnoreCase));
        contract.Status = allSigned ? ContractStatus.Completed : ContractStatus.PartiallySigned;
        if (allSigned)
        {
            contract.ConfirmBy = actor;
            contract.CompletedAt ??= now;
        }

        await db.SaveChangesAsync();
        return (true, $"Duyệt và ký hợp đồng '{contract.Code}' thành công!", await GetCustomerSigningModelAsync(token));
    }

    private static string CsvEsc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
