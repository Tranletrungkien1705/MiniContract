using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

// ═══════════════════════════════════════════════════════════════════════
// DTOs & ViewModels cho 12 màn Turbo-B Wave 4
// ═══════════════════════════════════════════════════════════════════════

public class HomeAboutVm
{
    public string AppName { get; set; } = "MiniContract — Q-Contract V10";
    public string Version { get; set; } = "10.4.0-turbo-b";
    public string Message { get; set; } = "Your application description page.";
    public string OrgName { get; set; } = "Demo Contract";
    public int ContractCount { get; set; }
    public int CustomerCount { get; set; }
    public int ProductCount { get; set; }
    public int ActiveUserCount { get; set; }
    public int BomCount { get; set; }
}

public class HomeContactInput
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public string? Actor { get; set; }
}

public class HomeContactVm
{
    public string Message { get; set; } = "Your contact page.";
    public OrgBranch? PrimaryOrg { get; set; }
    public List<HomeContactInquiry> Inquiries { get; set; } = [];
}

public class CustomerMainInfoInput
{
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? CustomerSourceNameActual { get; set; }
    public string? CustomerGender { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardCode { get; set; }
    public string? AreaCode { get; set; }
    public string? CustomerAvatarName { get; set; }
    public string? CustomerAvatarPath { get; set; }
    public string? CustomerAvatarSpec { get; set; }
    public bool? FlagCustomerAvatarPath { get; set; }
    public string? Network_NNTFullName { get; set; }
    public bool? FlagDealer { get; set; }
    public bool? FlagSupplier { get; set; }
    public bool? FlagShipper { get; set; }
    public bool? FlagEndUser { get; set; }
    public bool? FlagBank { get; set; }
    public bool? FlagInsurrance { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class CustomerAdditionalInfoInput
{
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? GovIDCardNo { get; set; }
    public string? GovIDType { get; set; }
    public string? GovIDCardDate { get; set; }
    public string? GovIDCardPlace { get; set; }
    public string? BankCode { get; set; }
    public string? BankAccountNo { get; set; }
    public string? BankName { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerNameEN { get; set; }
    public string? Fax { get; set; }
    public DateTime? CustomerDateOfBirth { get; set; }
    public string? Facebook { get; set; }
    public string? ZaloUserID { get; set; }
    public string? UserCodeOwner { get; set; }
    public string? InvoiceCustomerName { get; set; }
    public string? InvoiceOrgName { get; set; }
    public string? MST { get; set; }
    public string? TaxCode { get; set; }
    public string? InvoiceCustomerAddress { get; set; }
    public string? InvoiceEmailSend { get; set; }
    public string? GLN { get; set; }
    public string? Coordinates { get; set; }
    public Dictionary<string, string>? DynamicValues { get; set; }
    public string? Actor { get; set; }
}

public class CustomerWave4Vm
{
    public Customer Customer { get; set; } = new();
    public CustomerExtendedInfo Extended { get; set; } = new();
    public Dictionary<string, string> CustomDataDict { get; set; } = [];
    public List<Customer> Customers { get; set; } = [];
    public List<CustomerTypeMaster> CustomerTypes { get; set; } = [];
    public List<CustomerGroup> CustomerGroups { get; set; } = [];
    public List<CustomerSource> CustomerSources { get; set; } = [];
    public List<ProvinceMaster> Provinces { get; set; } = [];
    public List<DistrictMaster> Districts { get; set; } = [];
    public List<WardMaster> Wards { get; set; } = [];
    public List<AreaMaster> Areas { get; set; } = [];
    public List<GovIdTypeMaster> GovIdTypes { get; set; } = [];
    public List<CustomerDynamicField> DynamicFields { get; set; } = [];
    public List<ZaloCustomerInfo> ZaloCustomers { get; set; } = [];
    public bool IsCreate { get; set; }
}

public class CustomerDynamicFieldInput
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int? ControlType { get; set; }
    public int? DataType { get; set; }
    public string? DefaultValue { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class CustomerCheckInput
{
    public string? CustomerCodeSys { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? MST { get; set; }
}

public class CustomerCheckResultVm
{
    public bool Success { get; set; } = true;
    public string Action { get; set; } = "0"; // "1" = cảnh báo trùng, "0" = cho phép lưu
    public string? CustomerCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? Messages { get; set; }
}

public class QuickCustomerGroupInput
{
    public string? CustomerGrpCode { get; set; }
    public string CustomerGrpName { get; set; } = "";
    public string? CustomerGrpDesc { get; set; }
    public string? CustomerGrpCodeParent { get; set; }
    public string? Actor { get; set; }
}

public class QuickCustomerSourceInput
{
    public string? CustomerSourceCode { get; set; }
    public string CustomerSourceName { get; set; } = "";
    public string? CustomerSourceDesc { get; set; }
    public string? CustomerSourceCodeParent { get; set; }
    public string? Actor { get; set; }
}

public class QuickAreaInput
{
    public string? AreaCode { get; set; }
    public string AreaName { get; set; } = "";
    public string? AreaCodeParent { get; set; }
    public string? Actor { get; set; }
}

public class ProductBomPageVm
{
    public string SelectedProductCodeParent { get; set; } = "";
    public Product? ParentProduct { get; set; }
    public List<Product> ParentProducts { get; set; } = [];
    public List<Product> ComponentCandidates { get; set; } = [];
    public List<PrdBom> BomItems { get; set; } = [];
    public decimal TotalBomBuy { get; set; }
    public decimal TotalBomSell { get; set; }
}

public class PrdBomUpsertInput
{
    public string ProductCodeParent { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public decimal Qty { get; set; } = 1m;
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class ProductOtherInfoVm
{
    public Product Product { get; set; } = new();
    public List<Product> Products { get; set; } = [];
    public List<ProductDynamicField> DynamicFields { get; set; } = [];
    public Dictionary<string, string> DynamicValues { get; set; } = [];
}

public class ProductOtherInfoInput
{
    public string ProductCode { get; set; } = "";
    public string? ProductNameEN { get; set; }
    public string? ProductStd { get; set; }
    public bool? FlagSerial { get; set; }
    public bool? FlagLot { get; set; }
    public string? ProductOrigin { get; set; }
    public string? ProductExpiry { get; set; }
    public string? ProductQuyCach { get; set; }
    public string? ProductMnfUrl { get; set; }
    public string? ProductIntro { get; set; }
    public string? ProductUserGuide { get; set; }
    public string? ProductDrawing { get; set; }
    public string? CustomField1 { get; set; }
    public string? CustomField2 { get; set; }
    public string? CustomField3 { get; set; }
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
    public Dictionary<string, string>? DynamicValues { get; set; }
    public string? Actor { get; set; }
}

public class ChannelInfoVm
{
    public ChannelConfig Channel { get; set; } = new();
    public ChannelEmailConfig Email { get; set; } = new();
    public ChannelSmsConfig Sms { get; set; } = new();
    public ChannelZaloConfig Zalo { get; set; } = new();
    public int TotalSubmissionForms { get; set; }
    public int ActiveSubmissionForms { get; set; }
}

public class ChannelInfoPatchInput
{
    public string? ChannelTypeContract { get; set; }
    public string? ChannelTypeOTP { get; set; }
    public string? ChannelTypeAccessKey { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class EmailContentPageVm
{
    public string TemplateType { get; set; } = "GuiDoiTac";
    public string ContractCode { get; set; } = "";
    public string ContractNo { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string RecipientEmail { get; set; } = "";
    public string LinkUrl { get; set; } = "";
    public string OtpCode { get; set; } = "";
    public string FinishCustomerName { get; set; } = "";
    public string NNTFullName { get; set; } = "";
    public string UserNameCreate { get; set; } = "";
    public string PhoneNoCreate { get; set; } = "";
    public string EMailCreate { get; set; } = "";
    public string ApprDTimeUTC { get; set; } = "";
    public string FinishedDTimeUTC { get; set; } = "";
    public string MailFrom { get; set; } = "";
    public string DisplayNameMailFrom { get; set; } = "";
    public List<Contract> Contracts { get; set; } = [];
    public List<EmailContentDispatchLog> Logs { get; set; } = [];
}

public class EmailContentRenderInput
{
    public string TemplateType { get; set; } = "GuiDoiTac";
    public string? ContractCode { get; set; }
    public string? CustomerName { get; set; }
    public string? RecipientEmail { get; set; }
    public string? LinkUrl { get; set; }
    public string? OtpCode { get; set; }
    public string? FinishCustomerName { get; set; }
    public bool SendNow { get; set; }
    public string? Actor { get; set; }
}

public class ESignNotificationPageVm
{
    public string MessageCode { get; set; } = "session-expired";
    public string MessageText { get; set; } = "Phiên ký đã hết hạn";
    public string SubMessageText { get; set; } = "";
    public string Severity { get; set; } = "warning";
    public string? ContractCode { get; set; }
    public string? PartyCode { get; set; }
    public List<ESignNotificationRecord> Records { get; set; } = [];
}

public class ESignNotificationInput
{
    public string? ContractCode { get; set; }
    public string? PartyCode { get; set; }
    public string? UserToken { get; set; }
    public string MessageCode { get; set; } = "session-expired";
    public string? MessageText { get; set; }
    public string? SubMessageText { get; set; }
    public string? Severity { get; set; }
    public string? Actor { get; set; }
}

public interface ITurboBWave4Service
{
    // 1-2. Home About & Contact
    Task<HomeAboutVm> GetHomeAboutAsync();
    Task<HomeContactVm> GetHomeContactAsync();
    Task<(bool ok, string msg, HomeContactInquiry? data)> CreateContactInquiryAsync(HomeContactInput input);

    // 3-5. Mst_Customer (MainInformation, AdditionalInformation, Modals)
    Task<CustomerWave4Vm> GetCustomerWave4Async(string? customerCodeSys = null, string? customerCode = null);
    Task<(bool ok, string msg, CustomerWave4Vm? data)> SaveCustomerMainInfoAsync(CustomerMainInfoInput input, bool partial, bool standalone);
    Task<(bool ok, string msg, CustomerWave4Vm? data)> SaveCustomerAdditionalInfoAsync(CustomerAdditionalInfoInput input, bool partial);
    Task<List<CustomerDynamicField>> ListCustomerDynamicFieldsAsync();
    Task<(bool ok, string msg, CustomerDynamicField? data)> CreateCustomerDynamicFieldAsync(CustomerDynamicFieldInput input);
    Task<(bool ok, string msg, CustomerDynamicField? data)> UpdateCustomerDynamicFieldAsync(string code, CustomerDynamicFieldInput input);
    Task<CustomerCheckResultVm> CheckCustomerDuplicateAsync(CustomerCheckInput input);
    Task<(bool ok, string msg, CustomerGroup? data)> QuickAddCustomerGroupAsync(QuickCustomerGroupInput input);
    Task<(bool ok, string msg, CustomerSource? data)> QuickAddCustomerSourceAsync(QuickCustomerSourceInput input);
    Task<(bool ok, string msg, AreaMaster? data)> QuickAddAreaAsync(QuickAreaInput input);

    // 6-7. Mst_Product (GetBOM, ProductOtherInformation)
    Task<ProductBomPageVm> GetBomPageAsync(string? productCodeParent = null, string? keyword = null);
    Task<(bool ok, string msg, PrdBom? data)> UpsertBomItemAsync(PrdBomUpsertInput input);
    Task<(bool ok, string msg)> DeleteBomItemAsync(string productCodeParent, string productCode);
    Task<ProductOtherInfoVm> GetProductOtherInfoAsync(string? productCode = null);
    Task<(bool ok, string msg, Product? data)> SaveProductOtherInfoAsync(ProductOtherInfoInput input, bool partial);

    // 8. Mst_Channel (Mst_Channel_Info)
    Task<ChannelInfoVm> GetChannelInfoAsync();
    Task<(bool ok, string msg, ChannelInfoVm? data)> SaveChannelInfoAsync(ChannelInfoPatchInput input, bool partial);

    // 9-11. EmailContent (GuiDoiTac, GuiOTP, KetThucHD)
    Task<EmailContentPageVm> GetEmailContentAsync(string templateType, string? contractCode = null, string? customerName = null, string? linkUrl = null, string? otpCode = null, string? finishCustomerName = null);
    Task<(bool ok, string msg, EmailContentDispatchLog? data)> DispatchEmailContentAsync(EmailContentRenderInput input);

    // 12. ESign (Notification)
    Task<ESignNotificationPageVm> GetESignNotificationAsync(string? messageCode = null, string? contractCode = null, string? partyCode = null);
    Task<(bool ok, string msg, ESignNotificationRecord? data)> CreateESignNotificationAsync(ESignNotificationInput input);
    Task<(bool ok, string msg, ESignNotificationRecord? data)> ResolveESignNotificationAsync(int id, string? actor = null);
}

public class TurboBWave4Service(AppDbContext db, ITenantContext tenant) : ITurboBWave4Service
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly HashSet<string> ValidChannelTypes = new(StringComparer.OrdinalIgnoreCase) { "EMAIL", "SMS", "ZALO" };
    private static readonly HashSet<string> ValidEmailTemplates = new(StringComparer.OrdinalIgnoreCase) { "GuiDoiTac", "GuiOTP", "KetThucHD" };

    // ── 1-2. Home About & Contact ───────────────────────────────────────
    public async Task<HomeAboutVm> GetHomeAboutAsync()
    {
        var org = await db.Orgs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tenant.OrgId);
        return new HomeAboutVm
        {
            OrgName = org?.Name ?? "Demo Contract",
            ContractCount = await db.Contracts.CountAsync(),
            CustomerCount = await db.Customers.CountAsync(),
            ProductCount = await db.Products.CountAsync(),
            ActiveUserCount = await db.SysUsers.CountAsync(x => x.FlagActive),
            BomCount = await db.PrdBoms.CountAsync(x => x.FlagActive)
        };
    }

    public async Task<HomeContactVm> GetHomeContactAsync()
    {
        var orgBranch = await db.OrgBranches.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync();
        var inquiries = await db.HomeContactInquiries.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Take(30).ToListAsync();
        return new HomeContactVm { PrimaryOrg = orgBranch, Inquiries = inquiries };
    }

    public async Task<(bool ok, string msg, HomeContactInquiry? data)> CreateContactInquiryAsync(HomeContactInput input)
    {
        var name = (input.FullName ?? "").Trim();
        var email = (input.Email ?? "").Trim();
        var subject = (input.Subject ?? "").Trim();
        var message = (input.Message ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
            return (false, "Họ tên, Email và Nội dung liên hệ không được trống.", null);
        if (!EmailRegex.IsMatch(email))
            return (false, "Email liên hệ không đúng định dạng.", null);

        var row = new HomeContactInquiry
        {
            FullName = name,
            Email = email,
            Phone = input.Phone?.Trim(),
            Subject = string.IsNullOrWhiteSpace(subject) ? "Liên hệ hỗ trợ Q-Contract" : subject,
            Message = message,
            InquiryStatus = "NEW",
            CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        db.HomeContactInquiries.Add(row);
        await db.SaveChangesAsync();
        return (true, "Đã tiếp nhận thông tin liên hệ thành công.", row);
    }

    // ── 3-5. Mst_Customer (MainInformation, AdditionalInformation, Modals) ─
    public async Task<CustomerWave4Vm> GetCustomerWave4Async(string? customerCodeSys = null, string? customerCode = null)
    {
        var customers = await db.Customers.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        Customer? selected = null;
        var sysKey = (customerCodeSys ?? "").Trim();
        var codeKey = (customerCode ?? "").Trim();
        if (!string.IsNullOrEmpty(sysKey))
            selected = customers.FirstOrDefault(x => x.CustomerCodeSys == sysKey);
        else if (!string.IsNullOrEmpty(codeKey))
            selected = customers.FirstOrDefault(x => x.CustomerCode == codeKey);
        else
            selected = customers.FirstOrDefault();

        var isCreate = selected == null;
        selected ??= new Customer { CustomerType = "CN", CustomerGender = "MALE", FlagActive = true };

        CustomerExtendedInfo? ext = null;
        if (selected.Id > 0)
            ext = await db.CustomerExtendedInfos.FirstOrDefaultAsync(x => x.CustomerId == selected.Id || x.CustomerCodeSys == selected.CustomerCodeSys);
        ext ??= new CustomerExtendedInfo { CustomerId = selected.Id, CustomerCodeSys = selected.CustomerCodeSys };

        var dict = ParseDynamicDict(ext.ListOfCustDynamicFieldValue);

        return new CustomerWave4Vm
        {
            Customer = selected,
            Extended = ext,
            CustomDataDict = dict,
            Customers = customers,
            CustomerTypes = await db.CustomerTypeMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerTypeName).ToListAsync(),
            CustomerGroups = await db.CustomerGroups.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerGrpName).ToListAsync(),
            CustomerSources = await db.CustomerSources.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerSourceName).ToListAsync(),
            Provinces = await db.ProvinceMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.ProvinceName).ToListAsync(),
            Districts = await db.DistrictMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.DistrictName).ToListAsync(),
            Wards = await db.WardMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.WardName).ToListAsync(),
            Areas = await db.AreaMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.AreaName).ToListAsync(),
            GovIdTypes = await db.GovIdTypeMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.GovIDTypeName).ToListAsync(),
            DynamicFields = await db.CustomerDynamicFields.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.Id).ToListAsync(),
            ZaloCustomers = await db.ZaloCustomerInfos.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.display_name).ToListAsync(),
            IsCreate = isCreate
        };
    }

    public async Task<(bool ok, string msg, CustomerWave4Vm? data)> SaveCustomerMainInfoAsync(
        CustomerMainInfoInput input, bool partial, bool standalone)
    {
        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var sysKey = (input.CustomerCodeSys ?? "").Trim();
        var codeKey = (input.CustomerCode ?? "").Trim();

        Customer? cust = null;
        if (!string.IsNullOrEmpty(sysKey))
        {
            cust = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCodeSys == sysKey);
            if (cust == null)
                return (false, $"{ErrCode.Mst_Customer_CheckDB_CustomerNotFound}: Không tìm thấy khách hàng '{sysKey}'.", null);
        }
        else if (partial && !string.IsNullOrEmpty(codeKey))
        {
            cust = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCode == codeKey);
            if (cust == null)
                return (false, $"{ErrCode.Mst_Customer_CheckDB_CustomerNotFound}: Không tìm thấy khách hàng '{codeKey}'.", null);
        }

        if (cust == null)
        {

            if (string.IsNullOrWhiteSpace(codeKey))
                return (false, $"{ErrCode.Mst_Customer_Create_InvalidCtmCode}: Mã khách hàng không được trống.", null);
            var name = (input.CustomerName ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{ErrCode.Mst_Customer_Create_InvalidCtmName}: Tên khách hàng không được trống.", null);

            if (await db.Customers.AnyAsync(x => x.CustomerCode == codeKey))
                return (false, $"{ErrCode.Mst_Customer_CheckDB_CustomerExist}: Mã khách hàng '{codeKey}' đã tồn tại.", null);

            var cType = string.IsNullOrWhiteSpace(input.CustomerType) ? "CN" : input.CustomerType.Trim();
            if (!await db.CustomerTypeMasters.AnyAsync(x => x.CustomerType == cType))
                return (false, $"{ErrCode.Mst_Customer_Create_InvalidCtmType}: Loại khách hàng '{cType}' không hợp lệ.", null);

            var (typeName, grpName, srcName) = await ResolveCustomerLookupNamesAsync(cType, input.CustomerGrpCode, input.CustomerSourceCode);
            var (provName, distName, wardName, areaName) = await ResolveGeoNamesAsync(input.ProvinceCode, input.DistrictCode, input.WardCode, input.AreaCode);

            cust = new Customer
            {
                NetworkID = "NET01",
                CustomerCodeSys = string.IsNullOrEmpty(sysKey) ? "SYS-" + codeKey.ToUpperInvariant() : sysKey,
                CustomerCode = codeKey,
                CustomerName = name,
                CustomerType = cType,
                CustomerTypeName = typeName,
                CustomerGrpCode = input.CustomerGrpCode?.Trim(),
                CustomerGrpName = grpName,
                CustomerSourceCode = input.CustomerSourceCode?.Trim(),
                CustomerSourceName = srcName,
                CustomerGender = string.IsNullOrWhiteSpace(input.CustomerGender) ? "MALE" : input.CustomerGender.Trim(),
                CustomerPhoneNo = input.CustomerPhoneNo?.Trim(),
                CustomerMobilePhone = input.CustomerMobilePhone?.Trim(),
                CustomerAddress = input.CustomerAddress?.Trim(),
                ProvinceCode = input.ProvinceCode?.Trim(),
                ProvinceName = provName,
                DistrictCode = input.DistrictCode?.Trim(),
                DistrictName = distName,
                WardCode = input.WardCode?.Trim(),
                WardName = wardName,
                AreaCode = input.AreaCode?.Trim(),
                AreaName = areaName,
                FlagDealer = input.FlagDealer ?? false,
                FlagSupplier = input.FlagSupplier ?? false,
                FlagShipper = input.FlagShipper ?? false,
                FlagEndUser = input.FlagEndUser ?? false,
                FlagBank = input.FlagBank ?? false,
                FlagInsurrance = input.FlagInsurrance ?? false,
                FlagActive = input.FlagActive ?? true,
                Remark = input.Remark?.Trim(),
                CreateBy = actor,
                CreatedAt = DateTime.Now
            };
            db.Customers.Add(cust);
            await db.SaveChangesAsync();
        }
        else
        {
            if (input.CustomerName != null)
            {
                var trimmedName = input.CustomerName.Trim();
                if (string.IsNullOrWhiteSpace(trimmedName))
                    return (false, $"{ErrCode.Mst_Customer_Update_InvalidCtmName}: Tên khách hàng không được trống.", null);
                cust.CustomerName = trimmedName;
            }
            if (input.CustomerType != null)
            {
                var cType = input.CustomerType.Trim();
                if (!string.IsNullOrEmpty(cType) && !await db.CustomerTypeMasters.AnyAsync(x => x.CustomerType == cType))
                    return (false, $"{ErrCode.Mst_Customer_Create_InvalidCtmType}: Loại khách hàng '{cType}' không hợp lệ.", null);
                cust.CustomerType = cType;
            }
            if (input.CustomerGrpCode != null) cust.CustomerGrpCode = input.CustomerGrpCode.Trim();
            if (input.CustomerSourceCode != null) cust.CustomerSourceCode = input.CustomerSourceCode.Trim();
            if (input.CustomerGender != null) cust.CustomerGender = input.CustomerGender.Trim();
            if (input.CustomerPhoneNo != null || !partial) cust.CustomerPhoneNo = input.CustomerPhoneNo?.Trim() ?? (partial ? cust.CustomerPhoneNo : null);
            if (input.CustomerMobilePhone != null || !partial) cust.CustomerMobilePhone = input.CustomerMobilePhone?.Trim() ?? (partial ? cust.CustomerMobilePhone : null);
            if (input.CustomerAddress != null || !partial) cust.CustomerAddress = input.CustomerAddress?.Trim() ?? (partial ? cust.CustomerAddress : null);
            if (input.ProvinceCode != null) cust.ProvinceCode = input.ProvinceCode.Trim();
            if (input.DistrictCode != null) cust.DistrictCode = input.DistrictCode.Trim();
            if (input.WardCode != null) cust.WardCode = input.WardCode.Trim();
            if (input.AreaCode != null) cust.AreaCode = input.AreaCode.Trim();

            var (typeName, grpName, srcName) = await ResolveCustomerLookupNamesAsync(cust.CustomerType, cust.CustomerGrpCode, cust.CustomerSourceCode);
            cust.CustomerTypeName = typeName ?? cust.CustomerTypeName;
            cust.CustomerGrpName = grpName ?? cust.CustomerGrpName;
            cust.CustomerSourceName = srcName ?? cust.CustomerSourceName;

            var (provName, distName, wardName, areaName) = await ResolveGeoNamesAsync(cust.ProvinceCode, cust.DistrictCode, cust.WardCode, cust.AreaCode);
            cust.ProvinceName = provName ?? cust.ProvinceName;
            cust.DistrictName = distName ?? cust.DistrictName;
            cust.WardName = wardName ?? cust.WardName;
            cust.AreaName = areaName ?? cust.AreaName;

            if (input.FlagDealer.HasValue) cust.FlagDealer = input.FlagDealer.Value;
            if (input.FlagSupplier.HasValue) cust.FlagSupplier = input.FlagSupplier.Value;
            if (input.FlagShipper.HasValue) cust.FlagShipper = input.FlagShipper.Value;
            if (input.FlagEndUser.HasValue) cust.FlagEndUser = input.FlagEndUser.Value;
            if (input.FlagBank.HasValue) cust.FlagBank = input.FlagBank.Value;
            if (input.FlagInsurrance.HasValue) cust.FlagInsurrance = input.FlagInsurrance.Value;
            if (input.FlagActive.HasValue) cust.FlagActive = input.FlagActive.Value;
            if (input.Remark != null || !partial) cust.Remark = input.Remark?.Trim() ?? (partial ? cust.Remark : null);

            cust.LUBy = actor;
            cust.UpdatedAt = DateTime.Now;
            await db.SaveChangesAsync();
        }

        // Cập nhật phần mở rộng MainInformation (Avatar, CustomerSourceNameActual, Network_NNTFullName) — KHÔNG động vào DynamicValues/AdditionalInfo!
        var ext = await EnsureCustomerExtAsync(cust);
        if (input.CustomerSourceNameActual != null) ext.CustomerSourceNameActual = input.CustomerSourceNameActual.Trim();
        if (input.CustomerAvatarName != null) ext.CustomerAvatarName = input.CustomerAvatarName.Trim();
        if (input.CustomerAvatarPath != null) ext.CustomerAvatarPath = input.CustomerAvatarPath.Trim();
        if (input.CustomerAvatarSpec != null) ext.CustomerAvatarSpec = input.CustomerAvatarSpec.Trim();
        if (input.FlagCustomerAvatarPath.HasValue) ext.FlagCustomerAvatarPath = input.FlagCustomerAvatarPath.Value;
        if (input.Network_NNTFullName != null) ext.Network_NNTFullName = input.Network_NNTFullName.Trim();
        ext.LogLUDTimeUTC = now;
        ext.LogLUBy = actor;
        await db.SaveChangesAsync();

        return (true, $"Đã lưu thông tin chính khách hàng '{cust.CustomerName}' ({cust.CustomerCode}).", await GetCustomerWave4Async(cust.CustomerCodeSys));
    }

    public async Task<(bool ok, string msg, CustomerWave4Vm? data)> SaveCustomerAdditionalInfoAsync(
        CustomerAdditionalInfoInput input, bool partial)
    {
        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var sysKey = (input.CustomerCodeSys ?? "").Trim();
        var codeKey = (input.CustomerCode ?? "").Trim();

        Customer? cust = null;
        if (!string.IsNullOrEmpty(sysKey))
            cust = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCodeSys == sysKey);
        else if (!string.IsNullOrEmpty(codeKey))
            cust = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCode == codeKey);

        if (cust == null)
            return (false, $"{ErrCode.Mst_Customer_CheckDB_CustomerNotFound}: Không tìm thấy khách hàng để cập nhật thông tin bổ sung.", null);

        if (!string.IsNullOrWhiteSpace(input.ContactEmail) && !EmailRegex.IsMatch(input.ContactEmail.Trim()))
            return (false, $"{ErrCode.Mst_Customer_Update}: Email liên hệ (ContactEmail) không đúng định dạng.", null);
        if (!string.IsNullOrWhiteSpace(input.CustomerEmail) && !EmailRegex.IsMatch(input.CustomerEmail.Trim()))
            return (false, $"{ErrCode.Mst_Customer_Update}: Email khách hàng (CustomerEmail) không đúng định dạng.", null);
        if (!string.IsNullOrWhiteSpace(input.InvoiceEmailSend) && !EmailRegex.IsMatch(input.InvoiceEmailSend.Trim()))
            return (false, $"{ErrCode.Mst_Customer_Update}: Email nhận hóa đơn (InvoiceEmailSend) không đúng định dạng.", null);

        // Chỉ cập nhật các cột thuộc AdditionalInformation — CHỐNG WIPE MainInformation!
        if (input.RepresentName != null || !partial) cust.RepresentName = input.RepresentName?.Trim() ?? (partial ? cust.RepresentName : null);
        if (input.RepresentPosition != null || !partial) cust.RepresentPosition = input.RepresentPosition?.Trim() ?? (partial ? cust.RepresentPosition : null);
        if (input.GovIDCardNo != null || !partial) cust.GovIDCardNo = input.GovIDCardNo?.Trim() ?? (partial ? cust.GovIDCardNo : null);
        if (input.GovIDType != null || !partial) cust.GovIDType = input.GovIDType?.Trim() ?? (partial ? cust.GovIDType : null);
        if (input.BankCode != null) cust.BankCode = input.BankCode.Trim();
        if (input.BankAccountNo != null || !partial) cust.BankAccountNo = input.BankAccountNo?.Trim() ?? (partial ? cust.BankAccountNo : null);
        if (input.BankName != null || !partial) cust.BankName = input.BankName?.Trim() ?? (partial ? cust.BankName : null);
        if (input.ContactName != null || !partial) cust.ContactName = input.ContactName?.Trim() ?? (partial ? cust.ContactName : null);
        if (input.ContactPhone != null || !partial) cust.ContactPhone = input.ContactPhone?.Trim() ?? (partial ? cust.ContactPhone : null);
        if (input.ContactEmail != null || !partial) cust.ContactEmail = input.ContactEmail?.Trim() ?? (partial ? cust.ContactEmail : null);
        if (input.CustomerEmail != null) cust.CustomerEmail = input.CustomerEmail.Trim();
        if (input.CustomerNameEN != null) cust.CustomerNameEN = input.CustomerNameEN.Trim();
        if (input.Fax != null || !partial) cust.Fax = input.Fax?.Trim() ?? (partial ? cust.Fax : null);
        if (input.CustomerDateOfBirth.HasValue) cust.CustomerDateOfBirth = input.CustomerDateOfBirth;
        if (input.Facebook != null || !partial) cust.Facebook = input.Facebook?.Trim() ?? (partial ? cust.Facebook : null);
        if (input.ZaloUserID != null) cust.ZaloUserID = input.ZaloUserID.Trim();
        if (!string.IsNullOrWhiteSpace(input.Facebook) && string.IsNullOrWhiteSpace(cust.ZaloUserID))
            cust.ZaloUserID = input.Facebook.Trim();
        if (input.UserCodeOwner != null) cust.UserCodeOwner = input.UserCodeOwner.Trim();
        if (input.InvoiceCustomerName != null || !partial) cust.InvoiceCustomerName = input.InvoiceCustomerName?.Trim() ?? (partial ? cust.InvoiceCustomerName : null);
        if (input.InvoiceOrgName != null || !partial) cust.InvoiceOrgName = input.InvoiceOrgName?.Trim() ?? (partial ? cust.InvoiceOrgName : null);
        if (input.MST != null || !partial) cust.MST = input.MST?.Trim() ?? (partial ? cust.MST : null);
        if (input.TaxCode != null) cust.TaxCode = input.TaxCode.Trim();
        if (input.InvoiceCustomerAddress != null || !partial) cust.InvoiceCustomerAddress = input.InvoiceCustomerAddress?.Trim() ?? (partial ? cust.InvoiceCustomerAddress : null);
        if (input.InvoiceEmailSend != null || !partial) cust.InvoiceEmailSend = input.InvoiceEmailSend?.Trim() ?? (partial ? cust.InvoiceEmailSend : null);

        cust.LUBy = actor;
        cust.UpdatedAt = DateTime.Now;

        var ext = await EnsureCustomerExtAsync(cust);
        if (input.GovIDCardDate != null || !partial) ext.GovIDCardDate = input.GovIDCardDate?.Trim() ?? (partial ? ext.GovIDCardDate : null);
        if (input.GovIDCardPlace != null || !partial) ext.GovIDCardPlace = input.GovIDCardPlace?.Trim() ?? (partial ? ext.GovIDCardPlace : null);
        if (input.GLN != null || !partial) ext.GLN = input.GLN?.Trim() ?? (partial ? ext.GLN : null);
        if (input.Coordinates != null || !partial) ext.Coordinates = input.Coordinates?.Trim() ?? (partial ? ext.Coordinates : null);

        if (input.DynamicValues != null || !partial)
        {
            var dict = partial ? ParseDynamicDict(ext.ListOfCustDynamicFieldValue) : new Dictionary<string, string>();
            if (input.DynamicValues != null)
            {
                foreach (var kv in input.DynamicValues)
                {
                    var k = (kv.Key ?? "").Trim();
                    if (string.IsNullOrEmpty(k)) continue;
                    dict[k] = (kv.Value ?? "").Trim();
                }
            }
            ext.ListOfCustDynamicFieldValue = JsonSerializer.Serialize(dict);
        }

        ext.LogLUDTimeUTC = now;
        ext.LogLUBy = actor;
        await db.SaveChangesAsync();

        return (true, $"Đã lưu thông tin bổ sung khách hàng '{cust.CustomerName}'.", await GetCustomerWave4Async(cust.CustomerCodeSys));
    }

    public Task<List<CustomerDynamicField>> ListCustomerDynamicFieldsAsync()
        => db.CustomerDynamicFields.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

    public async Task<(bool ok, string msg, CustomerDynamicField? data)> CreateCustomerDynamicFieldAsync(CustomerDynamicFieldInput input)
    {
        var code = (input.Code ?? "").Trim();
        var title = (input.Title ?? "").Trim();
        if (string.IsNullOrWhiteSpace(title))
            return (false, $"{ErrCode.Customer_DynamicField_Create_InvalidOrganName}: Tên thông tin bổ sung không được trống.", null);
        if (string.IsNullOrWhiteSpace(code))
            code = SlugCode(title);

        if (await db.CustomerDynamicFields.AnyAsync(x => x.Code == code))
            return (false, $"{ErrCode.Customer_DynamicField_CheckDB_OrganExist}: Mã thông tin '{code}' đã tồn tại!", null);

        var row = new CustomerDynamicField
        {
            OrgID = "ORG01",
            NetworkID = "NET01",
            Code = code,
            Title = title,
            ControlType = input.ControlType is 0 or 1 or 3 ? input.ControlType.Value : 1,
            DataType = input.DataType is >= 1 and <= 6 ? input.DataType.Value : 1,
            DefaultValue = input.DefaultValue?.Trim(),
            FlagActive = input.FlagActive ?? true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.CustomerDynamicFields.Add(row);
        await db.SaveChangesAsync();
        return (true, "Tạo mới thông tin bổ sung thành công!", row);
    }

    public async Task<(bool ok, string msg, CustomerDynamicField? data)> UpdateCustomerDynamicFieldAsync(string code, CustomerDynamicFieldInput input)
    {
        var key = (code ?? "").Trim();
        var row = await db.CustomerDynamicFields.FirstOrDefaultAsync(x => x.Code == key);
        if (row == null)
            return (false, $"{ErrCode.Customer_DynamicField_CheckDB_OrganNotFound}: Không tìm thấy thông tin bổ sung '{key}'.", null);

        var title = (input.Title ?? "").Trim();
        if (string.IsNullOrWhiteSpace(title))
            return (false, $"{ErrCode.Customer_DynamicField_UpdateX_InvalidOrganName}: Tên thông tin bổ sung không được trống.", null);

        row.Title = title;
        if (input.ControlType is 0 or 1 or 3) row.ControlType = input.ControlType.Value;
        if (input.DataType is >= 1 and <= 6) row.DataType = input.DataType.Value;
        if (input.DefaultValue != null) row.DefaultValue = input.DefaultValue.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        await db.SaveChangesAsync();
        return (true, "Cập nhật thông tin bổ sung thành công!", row);
    }

    public async Task<CustomerCheckResultVm> CheckCustomerDuplicateAsync(CustomerCheckInput input)
    {
        var phone = (input.CustomerMobilePhone ?? "").Trim();
        var email = (input.ContactEmail ?? "").Trim();
        var mst = (input.MST ?? "").Trim();
        var selfSys = (input.CustomerCodeSys ?? "").Trim();

        if (string.IsNullOrEmpty(phone) && string.IsNullOrEmpty(email) && string.IsNullOrEmpty(mst))
            return new CustomerCheckResultVm { Success = true, Action = "0" };

        var candidates = await db.Customers
            .AsNoTracking()
            .Where(x => (!string.IsNullOrEmpty(phone) && x.CustomerMobilePhone == phone)
                     || (!string.IsNullOrEmpty(email) && x.ContactEmail == email)
                     || (!string.IsNullOrEmpty(mst) && x.MST == mst))
            .OrderBy(x => x.Id)
            .ToListAsync();

        foreach (var item in candidates)
        {
            if (!string.IsNullOrEmpty(selfSys) && item.CustomerCodeSys == selfSys)
                continue;
            if (!string.IsNullOrEmpty(phone) && item.CustomerMobilePhone == phone)
                return new CustomerCheckResultVm
                {
                    Success = true,
                    Action = "1",
                    CustomerCode = item.CustomerCode,
                    CustomerCodeSys = item.CustomerCodeSys,
                    Messages = $"Khách hàng có số điện thoại '{phone}' đã tồn tại. Bạn có muốn lấy thông tin KH hiện tại không?"
                };
            if (!string.IsNullOrEmpty(email) && item.ContactEmail == email)
                return new CustomerCheckResultVm
                {
                    Success = true,
                    Action = "1",
                    CustomerCode = item.CustomerCode,
                    CustomerCodeSys = item.CustomerCodeSys,
                    Messages = $"Khách hàng có email '{email}' đã tồn tại. Bạn có muốn lấy thông tin KH hiện tại không?"
                };
            if (!string.IsNullOrEmpty(mst) && item.MST == mst)
                return new CustomerCheckResultVm
                {
                    Success = true,
                    Action = "1",
                    CustomerCode = item.CustomerCode,
                    CustomerCodeSys = item.CustomerCodeSys,
                    Messages = $"Khách hàng có MST '{mst}' đã tồn tại. Bạn có muốn lấy thông tin KH hiện tại không?"
                };
        }

        return new CustomerCheckResultVm { Success = true, Action = "0" };
    }

    public async Task<(bool ok, string msg, CustomerGroup? data)> QuickAddCustomerGroupAsync(QuickCustomerGroupInput input)
    {
        var name = (input.CustomerGrpName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, $"{ErrCode.Mst_CustomerGroup_Create_InvalidOrganName}: Tên nhóm khách hàng không được trống.", null);

        var code = string.IsNullOrWhiteSpace(input.CustomerGrpCode) ? SlugCode(name) : input.CustomerGrpCode.Trim();
        if (await db.CustomerGroups.AnyAsync(x => x.CustomerGrpCode == code))
            return (false, $"{ErrCode.Mst_CustomerGroup_Create}: Mã nhóm khách hàng '{code}' đã tồn tại.", null);

        var parentCode = string.IsNullOrWhiteSpace(input.CustomerGrpCodeParent) ? null : input.CustomerGrpCodeParent.Trim();
        int level = 0;
        if (parentCode != null)
        {
            var parent = await db.CustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == parentCode);
            if (parent == null)
                return (false, $"{ErrCode.Mst_CustomerGroup_Create}: Không tìm thấy nhóm khách hàng cha '{parentCode}'.", null);
            level = parent.CustomerGrpLevel + 1;
        }

        var row = new CustomerGroup
        {
            OrgID = "ORG01",
            NetworkID = "NET01",
            CustomerGrpCode = code,
            CustomerGrpName = name,
            CustomerGrpDesc = input.CustomerGrpDesc?.Trim(),
            CustomerGrpCodeParent = parentCode,
            CustomerGrpLevel = level,
            FlagActive = true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.CustomerGroups.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm nhóm khách hàng '{row.CustomerGrpName}'.", row);
    }

    public async Task<(bool ok, string msg, CustomerSource? data)> QuickAddCustomerSourceAsync(QuickCustomerSourceInput input)
    {
        var name = (input.CustomerSourceName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, $"{ErrCode.Mst_CustomerSource_Create_InvalidOrganName}: Tên nguồn khách hàng không được trống.", null);

        var code = string.IsNullOrWhiteSpace(input.CustomerSourceCode) ? SlugCode(name) : input.CustomerSourceCode.Trim();
        if (await db.CustomerSources.AnyAsync(x => x.CustomerSourceCode == code))
            return (false, $"{ErrCode.Mst_CustomerSource_Create}: Mã nguồn khách hàng '{code}' đã tồn tại.", null);

        var parentCode = string.IsNullOrWhiteSpace(input.CustomerSourceCodeParent) ? null : input.CustomerSourceCodeParent.Trim();
        int level = 0;
        if (parentCode != null)
        {
            var parent = await db.CustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == parentCode);
            if (parent == null)
                return (false, $"{ErrCode.Mst_CustomerSource_Create}: Không tìm thấy nguồn khách cha '{parentCode}'.", null);
            level = parent.CustomerSourceLevel + 1;
        }

        var row = new CustomerSource
        {
            OrgID = "ORG01",
            NetworkID = "NET01",
            CustomerSourceCode = code,
            CustomerSourceName = name,
            CustomerSourceDesc = input.CustomerSourceDesc?.Trim(),
            CustomerSourceCodeParent = parentCode,
            CustomerSourceLevel = level,
            FlagActive = true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.CustomerSources.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm nguồn khách '{row.CustomerSourceName}'.", row);
    }

    public async Task<(bool ok, string msg, AreaMaster? data)> QuickAddAreaAsync(QuickAreaInput input)
    {
        var name = (input.AreaName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, $"{ErrCode.Mst_Area_Create_InvalidAreaName}: Tên khu vực không được trống.", null);

        var code = string.IsNullOrWhiteSpace(input.AreaCode) ? SlugCode(name) : input.AreaCode.Trim();
        if (await db.AreaMasters.AnyAsync(x => x.AreaCode == code))
            return (false, $"{ErrCode.Mst_Area_Create}: Mã khu vực '{code}' đã tồn tại.", null);

        var parentCode = string.IsNullOrWhiteSpace(input.AreaCodeParent) ? null : input.AreaCodeParent.Trim();
        int level = 0;
        if (parentCode != null)
        {
            var parent = await db.AreaMasters.FirstOrDefaultAsync(x => x.AreaCode == parentCode);
            if (parent == null)
                return (false, $"{ErrCode.Mst_Area_Create}: Không tìm thấy khu vực cha '{parentCode}'.", null);
            level = parent.AreaLevel + 1;
        }

        var row = new AreaMaster
        {
            OrgID = "ORG01",
            NetworkID = "NET01",
            AreaCode = code,
            AreaName = name,
            AreaCodeParent = parentCode,
            AreaLevel = level,
            FlagActive = true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim()
        };
        db.AreaMasters.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm khu vực '{row.AreaName}'.", row);
    }

    // ── 6-7. Mst_Product (GetBOM, ProductOtherInformation) ───────────────
    public async Task<ProductBomPageVm> GetBomPageAsync(string? productCodeParent = null, string? keyword = null)
    {
        var allProducts = await db.Products.AsNoTracking().Where(x => x.ProductLevelSys == "ROOTPRD").OrderBy(x => x.Id).ToListAsync();
        var parentKey = (productCodeParent ?? "").Trim();
        Product? parent = !string.IsNullOrEmpty(parentKey)
            ? allProducts.FirstOrDefault(x => x.ProductCode == parentKey)
            : allProducts.FirstOrDefault(x => x.ProductType == "COMBO") ?? allProducts.FirstOrDefault();

        var selectedParentCode = parent?.ProductCode ?? "";
        var bomItems = string.IsNullOrEmpty(selectedParentCode)
            ? []
            : await db.PrdBoms.AsNoTracking().Where(x => x.ProductCodeParent == selectedParentCode).OrderBy(x => x.Id).ToListAsync();

        var candidatesQuery = db.Products.AsNoTracking().Where(x => x.ProductLevelSys == "ROOTPRD" && !x.FlagFG && x.ProductCode != selectedParentCode);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{keyword.Trim()}%";
            candidatesQuery = candidatesQuery.Where(x =>
                EF.Functions.Like(x.ProductCode, pat) ||
                EF.Functions.Like(x.ProductCodeUser, pat) ||
                EF.Functions.Like(x.ProductName, pat));
        }
        var candidates = await candidatesQuery.AsNoTracking().OrderBy(x => x.ProductName).Take(50).ToListAsync();

        return new ProductBomPageVm
        {
            SelectedProductCodeParent = selectedParentCode,
            ParentProduct = parent,
            ParentProducts = allProducts,
            ComponentCandidates = candidates,
            BomItems = bomItems,
            TotalBomBuy = bomItems.Sum(x => x.Qty * x.mp_UPBuy),
            TotalBomSell = bomItems.Sum(x => x.Qty * x.mp_UPSell)
        };
    }

    public async Task<(bool ok, string msg, PrdBom? data)> UpsertBomItemAsync(PrdBomUpsertInput input)
    {
        var parentCode = (input.ProductCodeParent ?? "").Trim();
        var compCode = (input.ProductCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(parentCode))
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Mã hàng cha không được trống.", null);
        if (string.IsNullOrWhiteSpace(compCode))
            return (false, $"{ErrCode.Mst_Product_Update_Input_Prd_BOMTblNotFound}: Mã hàng thành phần BOM không được trống.", null);
        if (parentCode == compCode)
            return (false, $"{ErrCode.Mst_Product_Update_InvalidCOMBO}: Hàng hóa không thể tự làm thành phần BOM của chính nó.", null);
        if (input.Qty <= 0m)
            return (false, $"{ErrCode.Mst_Product_Update_InvalidCOMBO}: Số lượng thành phần BOM phải lớn hơn 0.", null);

        var parent = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == parentCode);
        if (parent == null)
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Không tìm thấy hàng hóa cha '{parentCode}'.", null);

        var comp = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == compCode);
        if (comp == null)
            return (false, $"{ErrCode.Mst_Product_Update_Input_Prd_BOMTblNotFound}: Không tìm thấy hàng thành phần '{compCode}'.", null);

        var now = DateTime.UtcNow;
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var existing = await db.PrdBoms.FirstOrDefaultAsync(x => x.ProductCodeParent == parentCode && x.ProductCode == compCode);
        if (existing == null)
        {
            existing = new PrdBom
            {
                OrgID = "ORG01",
                OrgIDParent = "ORG01",
                NetworkID = parent.NetworkID ?? "NET01",
                ProductCodeParent = parentCode,
                ProductCode = compCode,
                Qty = input.Qty,
                FlagActive = input.FlagActive ?? true,
                mp_ProductCode = comp.ProductCode,
                mp_ProductCodeUser = comp.ProductCodeUser,
                mp_ProductName = comp.ProductName,
                mp_UPBuy = comp.UPBuy,
                mp_UPSell = comp.UPSell,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.PrdBoms.Add(existing);
        }
        else
        {
            existing.Qty = input.Qty;
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
            existing.mp_ProductCodeUser = comp.ProductCodeUser;
            existing.mp_ProductName = comp.ProductName;
            existing.mp_UPBuy = comp.UPBuy;
            existing.mp_UPSell = comp.UPSell;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã lưu thành phần BOM '{comp.ProductName}' cho '{parent.ProductName}'.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteBomItemAsync(string productCodeParent, string productCode)
    {
        var parentCode = (productCodeParent ?? "").Trim();
        var compCode = (productCode ?? "").Trim();
        var row = await db.PrdBoms.FirstOrDefaultAsync(x => x.ProductCodeParent == parentCode && x.ProductCode == compCode);
        if (row == null)
            return (false, $"{ErrCode.Mst_Product_Update_Input_Prd_BOMTblNotFound}: Không tìm thấy dòng BOM '{compCode}' thuộc '{parentCode}'.");

        db.PrdBoms.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa thành phần BOM '{compCode}'.");
    }

    public async Task<ProductOtherInfoVm> GetProductOtherInfoAsync(string? productCode = null)
    {
        var products = await db.Products.AsNoTracking().Where(x => x.ProductLevelSys == "ROOTPRD").OrderBy(x => x.Id).ToListAsync();
        var key = (productCode ?? "").Trim();
        var selected = !string.IsNullOrEmpty(key)
            ? products.FirstOrDefault(x => x.ProductCode == key)
            : products.FirstOrDefault();
        selected ??= new Product();

        return new ProductOtherInfoVm
        {
            Product = selected,
            Products = products,
            DynamicFields = await db.ProductDynamicFields.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.Id).ToListAsync(),
            DynamicValues = ParseDynamicDict(selected.ListOfPrdDynamicFieldValue)
        };
    }

    public async Task<(bool ok, string msg, Product? data)> SaveProductOtherInfoAsync(ProductOtherInfoInput input, bool partial)
    {
        var code = (input.ProductCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Mã hàng hóa không được trống.", null);

        var prod = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == code);
        if (prod == null)
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Không tìm thấy hàng hóa '{code}'.", null);

        // Chỉ cập nhật nhóm trường ProductOtherInformation — CHỐNG WIPE thông tin chính (ProductName, UPBuy, UPSell, Group...)
        if (input.ProductNameEN != null || !partial) prod.ProductNameEN = input.ProductNameEN?.Trim() ?? (partial ? prod.ProductNameEN : null);
        if (input.ProductStd != null || !partial) prod.ProductStd = input.ProductStd?.Trim() ?? (partial ? prod.ProductStd : null);
        if (input.FlagSerial.HasValue) prod.FlagSerial = input.FlagSerial.Value;
        if (input.FlagLot.HasValue) prod.FlagLot = input.FlagLot.Value;
        if (input.ProductOrigin != null || !partial) prod.ProductOrigin = input.ProductOrigin?.Trim() ?? (partial ? prod.ProductOrigin : null);
        if (input.ProductExpiry != null || !partial) prod.ProductExpiry = input.ProductExpiry?.Trim() ?? (partial ? prod.ProductExpiry : null);
        if (input.ProductQuyCach != null || !partial) prod.ProductQuyCach = input.ProductQuyCach?.Trim() ?? (partial ? prod.ProductQuyCach : null);
        if (input.ProductMnfUrl != null || !partial) prod.ProductMnfUrl = input.ProductMnfUrl?.Trim() ?? (partial ? prod.ProductMnfUrl : null);
        if (input.ProductIntro != null || !partial) prod.ProductIntro = input.ProductIntro?.Trim() ?? (partial ? prod.ProductIntro : null);
        if (input.ProductUserGuide != null || !partial) prod.ProductUserGuide = input.ProductUserGuide?.Trim() ?? (partial ? prod.ProductUserGuide : null);
        if (input.ProductDrawing != null || !partial) prod.ProductDrawing = input.ProductDrawing?.Trim() ?? (partial ? prod.ProductDrawing : null);
        if (input.CustomField1 != null || !partial) prod.CustomField1 = input.CustomField1?.Trim() ?? (partial ? prod.CustomField1 : null);
        if (input.CustomField2 != null || !partial) prod.CustomField2 = input.CustomField2?.Trim() ?? (partial ? prod.CustomField2 : null);
        if (input.CustomField3 != null || !partial) prod.CustomField3 = input.CustomField3?.Trim() ?? (partial ? prod.CustomField3 : null);
        if (input.CustomField4 != null || !partial) prod.CustomField4 = input.CustomField4?.Trim() ?? (partial ? prod.CustomField4 : null);
        if (input.CustomField5 != null || !partial) prod.CustomField5 = input.CustomField5?.Trim() ?? (partial ? prod.CustomField5 : null);

        if (input.DynamicValues != null)
        {
            var dict = partial ? ParseDynamicDict(prod.ListOfPrdDynamicFieldValue) : new Dictionary<string, string>();
            foreach (var kv in input.DynamicValues)
            {
                var k = (kv.Key ?? "").Trim();
                if (!string.IsNullOrEmpty(k)) dict[k] = (kv.Value ?? "").Trim();
            }
            prod.ListOfPrdDynamicFieldValue = JsonSerializer.Serialize(dict);
        }

        prod.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        prod.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, $"Đã lưu thông tin khác cho hàng hóa '{prod.ProductName}'.", prod);
    }

    // ── 8. Mst_Channel (Mst_Channel_Info) ───────────────────────────────
    public async Task<ChannelInfoVm> GetChannelInfoAsync()
    {
        var ch = await db.ChannelConfigs.FirstOrDefaultAsync() ?? new ChannelConfig { OrgID = "ORG01", NetworkID = "NET01" };
        var email = await db.ChannelEmailConfigs.FirstOrDefaultAsync() ?? new ChannelEmailConfig();
        var sms = await db.ChannelSmsConfigs.FirstOrDefaultAsync() ?? new ChannelSmsConfig();
        var zalo = await db.ChannelZaloConfigs.FirstOrDefaultAsync() ?? new ChannelZaloConfig();
        return new ChannelInfoVm
        {
            Channel = ch,
            Email = email,
            Sms = sms,
            Zalo = zalo,
            TotalSubmissionForms = await db.SubmissionForms.CountAsync(),
            ActiveSubmissionForms = await db.SubmissionForms.CountAsync(x => x.FlagActive)
        };
    }

    public async Task<(bool ok, string msg, ChannelInfoVm? data)> SaveChannelInfoAsync(ChannelInfoPatchInput input, bool partial)
    {
        foreach (var chVal in new[] { input.ChannelTypeContract, input.ChannelTypeOTP, input.ChannelTypeAccessKey })
        {
            if (!string.IsNullOrWhiteSpace(chVal) && !ValidChannelTypes.Contains(chVal.Trim()))
                return (false, $"{ErrCode.Mst_ChannelType_CheckDB_ChannelTypeNotFound}: Loại kênh '{chVal}' không hợp lệ (chỉ chấp nhận EMAIL/SMS/ZALO).", null);
        }

        var ch = await db.ChannelConfigs.FirstOrDefaultAsync();
        if (ch == null)
        {
            ch = new ChannelConfig { OrgID = "ORG01", NetworkID = "NET01" };
            db.ChannelConfigs.Add(ch);
        }

        if (input.ChannelTypeContract != null) ch.ChannelTypeContract = input.ChannelTypeContract.Trim().ToUpperInvariant();
        else if (!partial) ch.ChannelTypeContract = "EMAIL";

        if (input.ChannelTypeOTP != null) ch.ChannelTypeOTP = input.ChannelTypeOTP.Trim().ToUpperInvariant();
        else if (!partial) ch.ChannelTypeOTP = "EMAIL";

        if (input.ChannelTypeAccessKey != null) ch.ChannelTypeAccessKey = input.ChannelTypeAccessKey.Trim().ToUpperInvariant();
        else if (!partial) ch.ChannelTypeAccessKey = "EMAIL";

        if (input.NetworkID != null) ch.NetworkID = input.NetworkID.Trim();
        if (input.FlagActive.HasValue) ch.FlagActive = input.FlagActive.Value;
        ch.LogLUDTimeUTC = DateTime.UtcNow;
        ch.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        await db.SaveChangesAsync();
        return (true, "Đã lưu thông tin kênh gửi mặc định (Mst_Channel_Info).", await GetChannelInfoAsync());
    }

    // ── 9-11. EmailContent (GuiDoiTac, GuiOTP, KetThucHD) ───────────────
    public async Task<EmailContentPageVm> GetEmailContentAsync(
        string templateType,
        string? contractCode = null,
        string? customerName = null,
        string? linkUrl = null,
        string? otpCode = null,
        string? finishCustomerName = null)
    {
        var normType = NormalizeTemplateType(templateType);
        var contracts = await db.Contracts.AsNoTracking().Include(x => x.Parties).OrderByDescending(x => x.Id).Take(30).ToListAsync();
        var key = (contractCode ?? "").Trim();
        var contract = !string.IsNullOrEmpty(key)
            ? contracts.FirstOrDefault(x => x.Code == key) ?? await db.Contracts.AsNoTracking().Include(x => x.Parties).FirstOrDefaultAsync(x => x.Code == key)
            : contracts.FirstOrDefault();

        var emailCfg = await db.ChannelEmailConfigs.FirstOrDefaultAsync();
        var partyB = contract?.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB) ?? contract?.Parties.FirstOrDefault();
        var activeOtp = contract != null
            ? await db.ContractVerifyOtps.Where(x => x.ContractCode == contract.Code && x.FlagActive).OrderByDescending(x => x.Id).FirstOrDefaultAsync()
            : null;

        var cCode = contract?.Code ?? "HD-2026-0001";
        var logs = await db.EmailContentDispatchLogs
            .AsNoTracking()
            .Where(x => x.TemplateType == normType)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Take(20).ToListAsync();

        return new EmailContentPageVm
        {
            TemplateType = normType,
            ContractCode = cCode,
            ContractNo = contract?.ContractNo ?? cCode,
            CustomerName = string.IsNullOrWhiteSpace(customerName) ? (partyB?.CustomerName ?? partyB?.Name ?? "Quý Đối tác") : customerName.Trim(),
            RecipientEmail = partyB?.Email ?? "doitac@example.com",
            LinkUrl = string.IsNullOrWhiteSpace(linkUrl) ? $"/ESign/CustomerSign?token={Uri.EscapeDataString(partyB?.UserToken ?? "")}" : linkUrl.Trim(),
            OtpCode = string.IsNullOrWhiteSpace(otpCode) ? (activeOtp?.OtpCode ?? "482910") : otpCode.Trim(),
            FinishCustomerName = string.IsNullOrWhiteSpace(finishCustomerName) ? (contract?.NNTFullName ?? "Công ty Cổ phần QContract") : finishCustomerName.Trim(),
            NNTFullName = contract?.NNTFullName ?? "Công ty Cổ phần QContract",
            UserNameCreate = contract?.UserNameCreate ?? "Admin QContract",
            PhoneNoCreate = contract?.PhoneNoCreate ?? "024.7300.9999",
            EMailCreate = contract?.EMailCreate ?? (emailCfg?.MailFrom ?? "support@vinacore.vn"),
            ApprDTimeUTC = (contract?.ApprAt ?? DateTime.UtcNow).ToString("yyyy-MM-dd HH:mm:ss"),
            FinishedDTimeUTC = (contract?.FinishedAt ?? DateTime.UtcNow).ToString("yyyy-MM-dd HH:mm:ss"),
            MailFrom = emailCfg?.MailFrom ?? "no-reply@vinacore.vn",
            DisplayNameMailFrom = emailCfg?.DisplayNameMailFrom ?? "Q-Contract",
            Contracts = contracts,
            Logs = logs
        };
    }

    public async Task<(bool ok, string msg, EmailContentDispatchLog? data)> DispatchEmailContentAsync(EmailContentRenderInput input)
    {
        if (!ValidEmailTemplates.Contains((input.TemplateType ?? "").Trim()))
            return (false, "Loại mẫu email không hợp lệ (chỉ chấp nhận GuiDoiTac, GuiOTP, KetThucHD).", null);

        var normType = NormalizeTemplateType(input.TemplateType!);
        var cCode = (input.ContractCode ?? "").Trim();
        Contract? contract = null;
        if (!string.IsNullOrEmpty(cCode))
        {
            contract = await db.Contracts.Include(x => x.Parties).FirstOrDefaultAsync(x => x.Code == cCode);
            if (contract == null)
                return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy hợp đồng '{cCode}'.", null);
        }

        var vm = await GetEmailContentAsync(normType, cCode, input.CustomerName, input.LinkUrl, input.OtpCode, input.FinishCustomerName);
        var recip = string.IsNullOrWhiteSpace(input.RecipientEmail) ? vm.RecipientEmail : input.RecipientEmail.Trim();
        if (input.SendNow && !EmailRegex.IsMatch(recip))
            return (false, "Email người nhận không đúng định dạng.", null);

        var subject = normType switch
        {
            "GuiOTP" => "MÃ XÁC THỰC OTP",
            "KetThucHD" => "THÔNG BÁO KẾT THÚC HỢP ĐỒNG ĐIỆN TỬ",
            _ => "HƯỚNG DẪN NHẬN HỢP ĐỒNG ĐIỆN TỬ"
        };

        var eCust = WebUtility.HtmlEncode(vm.CustomerName);
        var eNo = WebUtility.HtmlEncode(vm.ContractNo);
        var eUnit = WebUtility.HtmlEncode(vm.NNTFullName);
        var eLink = WebUtility.HtmlEncode(vm.LinkUrl);
        var eOtp = WebUtility.HtmlEncode(vm.OtpCode);
        var eFinish = WebUtility.HtmlEncode(vm.FinishCustomerName);

        var renderedHtml = normType switch
        {
            "GuiOTP" => $"<div><p>Kính gửi Quý {eCust}</p><p>Mã xác thực OTP của bạn là: <b>{eOtp}</b></p><p>Đơn vị tạo: {eUnit}</p></div>",
            "KetThucHD" => $"<div><p>Kính gửi Quý {eCust}</p><p>Hợp đồng điện tử số <b>{eNo}</b> đã được đề nghị kết thúc bởi <b>{eFinish}</b>.</p><p>Link: {eLink}</p></div>",
            _ => $"<div><p>Kính gửi Quý {eCust}</p><p>Số hợp đồng: <b>{eNo}</b> — Bên tạo: {eUnit}</p><p>Vui lòng ký xác nhận tại: {eLink}</p></div>"
        };

        var log = new EmailContentDispatchLog
        {
            TemplateType = normType,
            ContractCode = vm.ContractCode,
            ContractNo = vm.ContractNo,
            CustomerName = vm.CustomerName,
            RecipientEmail = recip,
            Subject = subject,
            LinkUrl = vm.LinkUrl,
            OtpCode = vm.OtpCode,
            FinishCustomerName = vm.FinishCustomerName,
            NNTFullName = vm.NNTFullName,
            UserNameCreate = vm.UserNameCreate,
            PhoneNoCreate = vm.PhoneNoCreate,
            EMailCreate = vm.EMailCreate,
            RenderedHtml = renderedHtml,
            DispatchStatus = input.SendNow ? "SENT" : "PREVIEW",
            CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        db.EmailContentDispatchLogs.Add(log);
        await db.SaveChangesAsync();
        return (true, input.SendNow ? $"Đã ghi nhận gửi mẫu {normType} tới {recip}." : $"Đã lưu bản xem trước mẫu {normType}.", log);
    }

    // ── 12. ESign (Notification) ────────────────────────────────────────
    public async Task<ESignNotificationPageVm> GetESignNotificationAsync(
        string? messageCode = null, string? contractCode = null, string? partyCode = null)
    {
        var code = string.IsNullOrWhiteSpace(messageCode) ? "session-expired" : messageCode.Trim();
        var (msgText, subText, sev) = ResolveNotificationTexts(code);
        var records = await db.ESignNotificationRecords
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Take(30).ToListAsync();

        return new ESignNotificationPageVm
        {
            MessageCode = code,
            MessageText = msgText,
            SubMessageText = subText,
            Severity = sev,
            ContractCode = contractCode?.Trim(),
            PartyCode = partyCode?.Trim(),
            Records = records
        };
    }

    public async Task<(bool ok, string msg, ESignNotificationRecord? data)> CreateESignNotificationAsync(ESignNotificationInput input)
    {
        var code = string.IsNullOrWhiteSpace(input.MessageCode) ? "session-expired" : input.MessageCode.Trim();
        var cCode = input.ContractCode?.Trim();
        if (!string.IsNullOrWhiteSpace(cCode))
        {
            if (!await db.Contracts.AnyAsync(x => x.Code == cCode))
                return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy hợp đồng '{cCode}'.", null);
        }

        var (defText, defSub, defSev) = ResolveNotificationTexts(code);
        var msgText = string.IsNullOrWhiteSpace(input.MessageText) ? defText : input.MessageText.Trim();
        var subText = string.IsNullOrWhiteSpace(input.SubMessageText) ? defSub : input.SubMessageText.Trim();
        var severity = string.IsNullOrWhiteSpace(input.Severity) ? defSev : input.Severity.Trim().ToLowerInvariant();
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        var rec = new ESignNotificationRecord
        {
            ContractCode = cCode,
            PartyCode = input.PartyCode?.Trim(),
            UserToken = input.UserToken?.Trim(),
            MessageCode = code,
            MessageText = msgText,
            SubMessageText = subText,
            Severity = severity,
            IsResolved = false,
            CreateBy = actor,
            CreatedAt = now,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.ESignNotificationRecords.Add(rec);
        await db.SaveChangesAsync();
        return (true, "Đã ghi nhận thông báo phiên ký ESign.", rec);
    }

    public async Task<(bool ok, string msg, ESignNotificationRecord? data)> ResolveESignNotificationAsync(int id, string? actor = null)
    {
        var rec = await db.ESignNotificationRecords.FirstOrDefaultAsync(x => x.Id == id);
        if (rec == null)
            return (false, $"{ErrCode.Contract_ContractParty_CheckDB_OrganNotFound}: Không tìm thấy thông báo ESign #{id}.", null);

        rec.IsResolved = true;
        rec.LogLUDTimeUTC = DateTime.UtcNow;
        rec.LogLUBy = string.IsNullOrWhiteSpace(actor) ? "web" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã đánh dấu đã xử lý thông báo #{id}.", rec);
    }

    // ── Helpers ─────────────────────────────────────────────────────────
    private async Task<CustomerExtendedInfo> EnsureCustomerExtAsync(Customer cust)
    {
        var ext = await db.CustomerExtendedInfos.FirstOrDefaultAsync(x => x.CustomerId == cust.Id || x.CustomerCodeSys == cust.CustomerCodeSys);
        if (ext == null)
        {
            ext = new CustomerExtendedInfo
            {
                CustomerId = cust.Id,
                CustomerCodeSys = cust.CustomerCodeSys,
                OrgID = "ORG01",
                CodeGuid = $"CUST-{cust.CustomerCodeSys}"
            };
            db.CustomerExtendedInfos.Add(ext);
        }
        return ext;
    }

    private async Task<(string? typeName, string? grpName, string? srcName)> ResolveCustomerLookupNamesAsync(
        string? customerType, string? grpCode, string? srcCode)
    {
        string? tn = null, gn = null, sn = null;
        if (!string.IsNullOrWhiteSpace(customerType))
        {
            var t = customerType.Trim();
            tn = (await db.CustomerTypeMasters.FirstOrDefaultAsync(x => x.CustomerType == t))?.CustomerTypeName;
        }
        if (!string.IsNullOrWhiteSpace(grpCode))
        {
            var g = grpCode.Trim();
            gn = (await db.CustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == g))?.CustomerGrpName;
        }
        if (!string.IsNullOrWhiteSpace(srcCode))
        {
            var s = srcCode.Trim();
            sn = (await db.CustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == s))?.CustomerSourceName;
        }
        return (tn, gn, sn);
    }

    private async Task<(string? provName, string? distName, string? wardName, string? areaName)> ResolveGeoNamesAsync(
        string? provinceCode, string? districtCode, string? wardCode, string? areaCode)
    {
        string? pn = null, dn = null, wn = null, an = null;
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var p = provinceCode.Trim();
            pn = (await db.ProvinceMasters.FirstOrDefaultAsync(x => x.ProvinceCode == p))?.ProvinceName;
        }
        if (!string.IsNullOrWhiteSpace(districtCode))
        {
            var d = districtCode.Trim();
            dn = (await db.DistrictMasters.FirstOrDefaultAsync(x => x.DistrictCode == d))?.DistrictName;
        }
        if (!string.IsNullOrWhiteSpace(wardCode))
        {
            var w = wardCode.Trim();
            wn = (await db.WardMasters.FirstOrDefaultAsync(x => x.WardCode == w))?.WardName;
        }
        if (!string.IsNullOrWhiteSpace(areaCode))
        {
            var a = areaCode.Trim();
            an = (await db.AreaMasters.FirstOrDefaultAsync(x => x.AreaCode == a))?.AreaName;
        }
        return (pn, dn, wn, an);
    }

    private static Dictionary<string, string> ParseDynamicDict(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static string SlugCode(string input)
    {
        var cleaned = Regex.Replace(input.Trim().ToUpperInvariant(), @"[^A-Z0-9]+", "_").Trim('_');
        return string.IsNullOrEmpty(cleaned) ? "CODE_" + DateTime.UtcNow.Ticks : cleaned;
    }

    private static string NormalizeTemplateType(string raw)
    {
        if (raw.Equals("GuiOTP", StringComparison.OrdinalIgnoreCase)) return "GuiOTP";
        if (raw.Equals("KetThucHD", StringComparison.OrdinalIgnoreCase)) return "KetThucHD";
        return "GuiDoiTac";
    }

    private static (string msgText, string subText, string severity) ResolveNotificationTexts(string messageCode) => messageCode switch
    {
        "error-signer-not-valid" => ("Không tìm thấy thông tin đối tác ký", "Vui lòng kiểm tra lại liên kết ký hoặc liên hệ đơn vị tạo hợp đồng.", "error"),
        "success" => ("Tài liệu đã được ký thành công", "Bạn sẽ nhận được bản sao cuối cùng của tài liệu.", "success"),
        _ => ("Phiên ký đã hết hạn", "Liên kết ký đã hết hiệu lực hoặc đã được xử lý trước đó.", "warning")
    };

    // Hằng mã lỗi thật trích nguyên văn từ VinaContract/VinaCore.Contract.Constants/Error*.cs
    private static class ErrCode
    {
        public const string Mst_Customer_CheckDB_CustomerNotFound = "ErrVinaContract.Mst_Customer_CheckDB_CustomerNotFound";
        public const string Mst_Customer_CheckDB_CustomerExist = "ErrVinaContract.Mst_Customer_CheckDB_CustomerExist";
        public const string Mst_Customer_Create_InvalidCtmCode = "ErrVinaContract.Mst_Customer_Create_InvalidCtmCode";
        public const string Mst_Customer_Create_InvalidCtmName = "ErrVinaContract.Mst_Customer_Create_InvalidCtmName";
        public const string Mst_Customer_Create_InvalidCtmType = "ErrVinaContract.Mst_Customer_Create_InvalidCtmType";
        public const string Mst_Customer_Update = "ErrVinaContract.Mst_Customer_Update";
        public const string Mst_Customer_Update_InvalidCtmName = "ErrVinaContract.Mst_Customer_Update_InvalidCtmName";

        public const string Customer_DynamicField_CheckDB_OrganNotFound = "ErridnDMS.Customer_DynamicField_CheckDB_OrganNotFound";
        public const string Customer_DynamicField_CheckDB_OrganExist = "ErridnDMS.Customer_DynamicField_CheckDB_OrganExist";
        public const string Customer_DynamicField_Create_InvalidOrganName = "ErridnDMS.Customer_DynamicField_Create_InvalidOrganName";
        public const string Customer_DynamicField_UpdateX_InvalidOrganName = "ErridnDMS.Customer_DynamicField_UpdateX_InvalidOrganName";

        public const string Mst_CustomerGroup_Create = "ErrProductCenter.Mst_CustomerGroup_Create";
        public const string Mst_CustomerGroup_Create_InvalidOrganName = "ErrProductCenter.Mst_CustomerGroup_Create_InvalidOrganName";
        public const string Mst_CustomerSource_Create = "ErrProductCenter.Mst_CustomerSource_Create";
        public const string Mst_CustomerSource_Create_InvalidOrganName = "ErrProductCenter.Mst_CustomerSource_Create_InvalidOrganName";
        public const string Mst_Area_Create = "ErridnDMS.Mst_Area_Create";
        public const string Mst_Area_Create_InvalidAreaName = "ErridnDMS.Mst_Area_Create_InvalidAreaName";

        public const string Mst_Product_CheckDB_ProductNotFound = "ErrVinaContract.Mst_Product_CheckDB_ProductNotFound";
        public const string Mst_Product_Update_Input_Prd_BOMTblNotFound = "ErrVinaContract.Mst_Product_Update_Input_Prd_BOMTblNotFound";
        public const string Mst_Product_Update_InvalidCOMBO = "ErrVinaContract.Mst_Product_Update_InvalidCOMBO";

        public const string Mst_ChannelType_CheckDB_ChannelTypeNotFound = "ErrVinaContract.Mst_ChannelType_CheckDB_ChannelTypeNotFound";
        public const string Contract_Contract_CheckDB_OrganNotFound = "ErrVinaContract.Contract_Contract_CheckDB_OrganNotFound";
        public const string Contract_ContractParty_CheckDB_OrganNotFound = "ErrVinaContract.Contract_ContractParty_CheckDB_OrganNotFound";
    }
}
