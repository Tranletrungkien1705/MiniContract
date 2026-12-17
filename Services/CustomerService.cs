using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public class CustomerSearchFilter
{
    public string? Keyword { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? MobilePhone { get; set; }
    public string? ContactEmail { get; set; }
    public bool? FlagActive { get; set; }
    public bool FlagDealer { get; set; }
    public bool FlagSupplier { get; set; }
    public bool FlagEndUser { get; set; }
    public bool FlagShipper { get; set; }
    public bool FlagBank { get; set; }
    public bool FlagInsurrance { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 15;
}

public class CustomerPopupSearchFilter
{
    public string? Keyword { get; set; }
    public string? CustomerTypes { get; set; }
    public string? CustomerGrpCodes { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 10;
}

public record CustomerListPage(List<Customer> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public record CustomerLookupsVm(
    List<CustomerGroup> Groups,
    List<CustomerTypeMaster> Types,
    List<CustomerSource> Sources);

public class CustomerUpsertInput
{
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerNameEN { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerGrpCode { get; set; }
    public string? CustomerSourceCode { get; set; }
    public string? CustomerSourceNameActual { get; set; }
    public string? CustomerGender { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
    public DateTime? CustomerDateOfBirth { get; set; }
    public string? CustomerAvatarName { get; set; }
    public string? CustomerAvatarPath { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? WardCode { get; set; }
    public string? WardName { get; set; }
    public string? AreaCode { get; set; }
    public string? AreaName { get; set; }
    public string? GovIDType { get; set; }
    public string? GovIDCardNo { get; set; }
    public DateTime? GovIDCardDate { get; set; }
    public string? GovIDCardPlace { get; set; }
    public string? ListOfCustDynamicFieldValue { get; set; }
    public string? GLN { get; set; }
    public string? TaxCode { get; set; }
    public string? MST { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? UserCodeOwner { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Fax { get; set; }
    public string? Facebook { get; set; }
    public string? InvoiceCustomerName { get; set; }
    public string? InvoiceCustomerAddress { get; set; }
    public string? InvoiceOrgName { get; set; }
    public string? InvoiceEmailSend { get; set; }
    public bool? FlagDealer { get; set; }
    public bool? FlagSupplier { get; set; }
    public bool? FlagEndUser { get; set; }
    public bool? FlagShipper { get; set; }
    public bool? FlagBank { get; set; }
    public bool? FlagInsurrance { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public interface ICustomerService
{
    Task<CustomerLookupsVm> GetLookupsAsync();
    Task<CustomerListPage> SearchAsync(CustomerSearchFilter filter);
    Task<CustomerListPage> PopupSearchAsync(CustomerPopupSearchFilter filter);
    Task<List<Customer>> QuickSearchAsync(string? mst, string? name, string? phone, string? email);
    Task<Customer?> GetAsync(int id);
    Task<(bool ok, string msg, Customer? data)> CreateAsync(CustomerUpsertInput input);
    Task<(bool ok, string msg, Customer? data)> UpdateAsync(int id, CustomerUpsertInput input);
    Task<(bool ok, string msg, int count)> DeleteAsync(List<int> ids);
    Task<(bool ok, string msg, int count)> SetActiveAsync(List<int> ids, bool active);
    Task<(bool ok, string msg, int added, int skipped)> ImportRowsAsync(List<CustomerUpsertInput> rows);
    Task<byte[]> ExportCsvAsync(CustomerSearchFilter filter);
    byte[] ExportTemplateCsv();
}

public class CustomerService(AppDbContext db) : ICustomerService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<CustomerLookupsVm> GetLookupsAsync() => new(
        await db.CustomerGroups.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerGrpName).ToListAsync(),
        await db.CustomerTypeMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerTypeName).ToListAsync(),
        await db.CustomerSources.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerSourceName).ToListAsync()
    );

    public async Task<CustomerListPage> SearchAsync(CustomerSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 15;

        var query = db.Customers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pat = $"%{filter.Keyword.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.CustomerCode, pat) ||
                EF.Functions.Like(x.CustomerName, pat) ||
                (x.MST != null && EF.Functions.Like(x.MST, pat)) ||
                (x.TaxCode != null && EF.Functions.Like(x.TaxCode, pat)));
        }
        if (!string.IsNullOrWhiteSpace(filter.CustomerGrpCode))
        {
            var g = filter.CustomerGrpCode.Trim();
            query = query.Where(x => x.CustomerGrpCode == g);
        }
        if (!string.IsNullOrWhiteSpace(filter.CustomerType))
        {
            var t = filter.CustomerType.Trim();
            query = query.Where(x => x.CustomerType == t);
        }
        if (!string.IsNullOrWhiteSpace(filter.CustomerSourceCode))
        {
            var s = filter.CustomerSourceCode.Trim();
            query = query.Where(x => x.CustomerSourceCode == s);
        }
        if (!string.IsNullOrWhiteSpace(filter.MobilePhone))
        {
            var pat = $"%{filter.MobilePhone.Trim()}%";
            query = query.Where(x =>
                (x.CustomerMobilePhone != null && EF.Functions.Like(x.CustomerMobilePhone, pat)) ||
                (x.CustomerPhoneNo != null && EF.Functions.Like(x.CustomerPhoneNo, pat)));
        }
        if (!string.IsNullOrWhiteSpace(filter.ContactEmail))
        {
            var pat = $"%{filter.ContactEmail.Trim()}%";
            query = query.Where(x =>
                (x.ContactEmail != null && EF.Functions.Like(x.ContactEmail, pat)) ||
                (x.CustomerEmail != null && EF.Functions.Like(x.CustomerEmail, pat)));
        }
        if (filter.FlagActive.HasValue)
            query = query.Where(x => x.FlagActive == filter.FlagActive.Value);
        if (filter.FlagDealer) query = query.Where(x => x.FlagDealer);
        if (filter.FlagSupplier) query = query.Where(x => x.FlagSupplier);
        if (filter.FlagEndUser) query = query.Where(x => x.FlagEndUser);
        if (filter.FlagShipper) query = query.Where(x => x.FlagShipper);
        if (filter.FlagBank) query = query.Where(x => x.FlagBank);
        if (filter.FlagInsurrance) query = query.Where(x => x.FlagInsurrance);

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;

        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new CustomerListPage(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<CustomerListPage> PopupSearchAsync(CustomerPopupSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 10;

        var query = db.Customers.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pat = $"%{filter.Keyword.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.CustomerCode, pat) ||
                EF.Functions.Like(x.CustomerName, pat) ||
                (x.MST != null && EF.Functions.Like(x.MST, pat)));
        }

        if (!string.IsNullOrWhiteSpace(filter.CustomerTypes))
        {
            var types = filter.CustomerTypes
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            if (types.Count > 0)
                query = query.Where(x => x.CustomerType != null && types.Contains(x.CustomerType));
        }

        if (!string.IsNullOrWhiteSpace(filter.CustomerGrpCodes))
        {
            var grps = filter.CustomerGrpCodes
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            if (grps.Count > 0)
                query = query.Where(x => x.CustomerGrpCode != null && grps.Contains(x.CustomerGrpCode));
        }

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;

        var items = await query
            .AsNoTracking()
            .OrderBy(x => x.CustomerCode)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new CustomerListPage(items, page, pageSize, totalCount, totalPages);
    }

    public async Task<List<Customer>> QuickSearchAsync(string? mst, string? name, string? phone, string? email)
    {
        var query = db.Customers.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var pat = $"%{mst.Trim()}%";
            query = query.Where(x => x.MST != null && EF.Functions.Like(x.MST, pat));
        }
        if (!string.IsNullOrWhiteSpace(name))
        {
            var pat = $"%{name.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.CustomerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var pat = $"%{phone.Trim()}%";
            query = query.Where(x =>
                (x.CustomerPhoneNo != null && EF.Functions.Like(x.CustomerPhoneNo, pat)) ||
                (x.CustomerMobilePhone != null && EF.Functions.Like(x.CustomerMobilePhone, pat)));
        }
        if (!string.IsNullOrWhiteSpace(email))
        {
            var pat = $"%{email.Trim()}%";
            query = query.Where(x =>
                (x.CustomerEmail != null && EF.Functions.Like(x.CustomerEmail, pat)) ||
                (x.ContactEmail != null && EF.Functions.Like(x.ContactEmail, pat)));
        }

        return await query.AsNoTracking().OrderBy(x => x.CustomerCode).Take(50).ToListAsync();
    }

    public Task<Customer?> GetAsync(int id) => db.Customers.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, Customer? data)> CreateAsync(CustomerUpsertInput input)
    {
        var code = (input.CustomerCode ?? "").Trim();
        var name = (input.CustomerName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, "Mã khách hàng (CustomerCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, "Tên khách hàng (CustomerName) không được trống.", null);

        var emailCheck = input.ContactEmail ?? input.CustomerEmail;
        if (!string.IsNullOrWhiteSpace(emailCheck) && !EmailRegex.IsMatch(emailCheck.Trim()))
            return (false, "Email khách hàng không đúng định dạng.", null);

        var lowerCode = code.ToLower();
        if (await db.Customers.AnyAsync(x => x.CustomerCode.ToLower() == lowerCode))
            return (false, $"Mã khách hàng '{code}' đã tồn tại.", null);

        var (typeName, grpName, srcName) = await ResolveLookupNamesAsync(
            input.CustomerType, input.CustomerGrpCode, input.CustomerSourceCode);

        var entity = new Customer
        {
            NetworkID = "NET01",
            CustomerCodeSys = "SYS-" + code.ToUpperInvariant(),
            CustomerCode = code,
            CustomerName = name,
            CustomerNameEN = input.CustomerNameEN?.Trim(),
            CustomerType = input.CustomerType?.Trim(),
            CustomerTypeName = typeName,
            CustomerGrpCode = input.CustomerGrpCode?.Trim(),
            CustomerGrpName = grpName,
            CustomerSourceCode = input.CustomerSourceCode?.Trim(),
            CustomerSourceName = srcName,
            CustomerSourceNameActual = input.CustomerSourceNameActual?.Trim(),
            CustomerGender = input.CustomerGender?.Trim(),
            CustomerPhoneNo = input.CustomerPhoneNo?.Trim(),
            CustomerMobilePhone = input.CustomerMobilePhone?.Trim(),
            CustomerAddress = input.CustomerAddress?.Trim(),
            CustomerEmail = (input.CustomerEmail ?? input.ContactEmail)?.Trim(),
            CustomerDateOfBirth = input.CustomerDateOfBirth,
            CustomerAvatarName = input.CustomerAvatarName?.Trim(),
            CustomerAvatarPath = input.CustomerAvatarPath?.Trim(),
            ProvinceCode = input.ProvinceCode?.Trim(),
            ProvinceName = input.ProvinceName?.Trim(),
            DistrictCode = input.DistrictCode?.Trim(),
            DistrictName = input.DistrictName?.Trim(),
            WardCode = input.WardCode?.Trim(),
            WardName = input.WardName?.Trim(),
            AreaCode = input.AreaCode?.Trim(),
            AreaName = input.AreaName?.Trim(),
            GovIDType = input.GovIDType?.Trim(),
            GovIDCardNo = input.GovIDCardNo?.Trim(),
            GovIDCardDate = input.GovIDCardDate,
            GovIDCardPlace = input.GovIDCardPlace?.Trim(),
            ListOfCustDynamicFieldValue = input.ListOfCustDynamicFieldValue?.Trim(),
            GLN = input.GLN?.Trim(),
            TaxCode = (input.TaxCode ?? input.MST)?.Trim(),
            MST = (input.MST ?? input.TaxCode)?.Trim(),
            BankCode = input.BankCode?.Trim(),
            BankName = input.BankName?.Trim(),
            BankAccountNo = input.BankAccountNo?.Trim(),
            RepresentName = input.RepresentName?.Trim(),
            RepresentPosition = input.RepresentPosition?.Trim(),
            UserCodeOwner = input.UserCodeOwner?.Trim(),
            ContactName = input.ContactName?.Trim(),
            ContactPhone = (input.ContactPhone ?? input.CustomerMobilePhone)?.Trim(),
            ContactEmail = (input.ContactEmail ?? input.CustomerEmail)?.Trim(),
            Fax = input.Fax?.Trim(),
            Facebook = input.Facebook?.Trim(),
            InvoiceCustomerName = input.InvoiceCustomerName?.Trim(),
            InvoiceCustomerAddress = input.InvoiceCustomerAddress?.Trim(),
            InvoiceOrgName = input.InvoiceOrgName?.Trim(),
            InvoiceEmailSend = input.InvoiceEmailSend?.Trim(),
            FlagDealer = input.FlagDealer ?? false,
            FlagSupplier = input.FlagSupplier ?? false,
            FlagEndUser = input.FlagEndUser ?? false,
            FlagShipper = input.FlagShipper ?? false,
            FlagBank = input.FlagBank ?? false,
            FlagInsurrance = input.FlagInsurrance ?? false,
            FlagActive = input.FlagActive ?? true,
            Remark = input.Remark?.Trim(),
            CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
            CreatedAt = DateTime.Now
        };
        db.Customers.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo khách hàng '{entity.CustomerName}' ({entity.CustomerCode}).", entity);
    }

    public async Task<(bool ok, string msg, Customer? data)> UpdateAsync(int id, CustomerUpsertInput input)
    {
        var entity = await GetAsync(id);
        if (entity == null) return (false, "Không tìm thấy khách hàng.", null);

        var code = input.CustomerCode != null ? input.CustomerCode.Trim() : entity.CustomerCode;
        var name = input.CustomerName != null ? input.CustomerName.Trim() : entity.CustomerName;
        if (string.IsNullOrWhiteSpace(code)) return (false, "Mã khách hàng (CustomerCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, "Tên khách hàng (CustomerName) không được trống.", null);

        var emailCheck = input.ContactEmail ?? input.CustomerEmail;
        if (!string.IsNullOrWhiteSpace(emailCheck) && !EmailRegex.IsMatch(emailCheck.Trim()))
            return (false, "Email khách hàng không đúng định dạng.", null);

        var lowerCode = code.ToLower();
        if (await db.Customers.AnyAsync(x => x.Id != id && x.CustomerCode.ToLower() == lowerCode))
            return (false, $"Mã khách hàng '{code}' đã tồn tại ở khách hàng khác.", null);

        entity.CustomerCode = code;
        entity.CustomerName = name;
        if (input.CustomerNameEN != null) entity.CustomerNameEN = input.CustomerNameEN.Trim();
        if (input.CustomerType != null) entity.CustomerType = input.CustomerType.Trim();
        if (input.CustomerGrpCode != null) entity.CustomerGrpCode = input.CustomerGrpCode.Trim();
        if (input.CustomerSourceCode != null) entity.CustomerSourceCode = input.CustomerSourceCode.Trim();

        var (typeName, grpName, srcName) = await ResolveLookupNamesAsync(
            entity.CustomerType, entity.CustomerGrpCode, entity.CustomerSourceCode);
        entity.CustomerTypeName = typeName ?? entity.CustomerTypeName;
        entity.CustomerGrpName = grpName ?? entity.CustomerGrpName;
        entity.CustomerSourceName = srcName ?? entity.CustomerSourceName;

        if (input.CustomerSourceNameActual != null) entity.CustomerSourceNameActual = input.CustomerSourceNameActual.Trim();
        if (input.CustomerGender != null) entity.CustomerGender = input.CustomerGender.Trim();
        if (input.CustomerPhoneNo != null) entity.CustomerPhoneNo = input.CustomerPhoneNo.Trim();
        if (input.CustomerMobilePhone != null) entity.CustomerMobilePhone = input.CustomerMobilePhone.Trim();
        if (input.CustomerAddress != null) entity.CustomerAddress = input.CustomerAddress.Trim();
        if (input.CustomerEmail != null) entity.CustomerEmail = input.CustomerEmail.Trim();
        if (input.CustomerDateOfBirth.HasValue) entity.CustomerDateOfBirth = input.CustomerDateOfBirth;
        if (input.CustomerAvatarName != null) entity.CustomerAvatarName = input.CustomerAvatarName.Trim();
        if (input.CustomerAvatarPath != null) entity.CustomerAvatarPath = input.CustomerAvatarPath.Trim();
        if (input.ProvinceCode != null) entity.ProvinceCode = input.ProvinceCode.Trim();
        if (input.ProvinceName != null) entity.ProvinceName = input.ProvinceName.Trim();
        if (input.DistrictCode != null) entity.DistrictCode = input.DistrictCode.Trim();
        if (input.DistrictName != null) entity.DistrictName = input.DistrictName.Trim();
        if (input.WardCode != null) entity.WardCode = input.WardCode.Trim();
        if (input.WardName != null) entity.WardName = input.WardName.Trim();
        if (input.AreaCode != null) entity.AreaCode = input.AreaCode.Trim();
        if (input.AreaName != null) entity.AreaName = input.AreaName.Trim();
        if (input.GovIDType != null) entity.GovIDType = input.GovIDType.Trim();
        if (input.GovIDCardNo != null) entity.GovIDCardNo = input.GovIDCardNo.Trim();
        if (input.GovIDCardDate.HasValue) entity.GovIDCardDate = input.GovIDCardDate;
        if (input.GovIDCardPlace != null) entity.GovIDCardPlace = input.GovIDCardPlace.Trim();
        if (input.ListOfCustDynamicFieldValue != null) entity.ListOfCustDynamicFieldValue = input.ListOfCustDynamicFieldValue.Trim();
        if (input.GLN != null) entity.GLN = input.GLN.Trim();
        if (input.TaxCode != null) entity.TaxCode = input.TaxCode.Trim();
        if (input.MST != null) entity.MST = input.MST.Trim();
        if (input.BankCode != null) entity.BankCode = input.BankCode.Trim();
        if (input.BankName != null) entity.BankName = input.BankName.Trim();
        if (input.BankAccountNo != null) entity.BankAccountNo = input.BankAccountNo.Trim();
        if (input.RepresentName != null) entity.RepresentName = input.RepresentName.Trim();
        if (input.RepresentPosition != null) entity.RepresentPosition = input.RepresentPosition.Trim();
        if (input.UserCodeOwner != null) entity.UserCodeOwner = input.UserCodeOwner.Trim();
        if (input.ContactName != null) entity.ContactName = input.ContactName.Trim();
        if (input.ContactPhone != null) entity.ContactPhone = input.ContactPhone.Trim();
        if (input.ContactEmail != null) entity.ContactEmail = input.ContactEmail.Trim();
        if (input.Fax != null) entity.Fax = input.Fax.Trim();
        if (input.Facebook != null) entity.Facebook = input.Facebook.Trim();
        if (input.InvoiceCustomerName != null) entity.InvoiceCustomerName = input.InvoiceCustomerName.Trim();
        if (input.InvoiceCustomerAddress != null) entity.InvoiceCustomerAddress = input.InvoiceCustomerAddress.Trim();
        if (input.InvoiceOrgName != null) entity.InvoiceOrgName = input.InvoiceOrgName.Trim();
        if (input.InvoiceEmailSend != null) entity.InvoiceEmailSend = input.InvoiceEmailSend.Trim();
        if (input.FlagDealer.HasValue) entity.FlagDealer = input.FlagDealer.Value;
        if (input.FlagSupplier.HasValue) entity.FlagSupplier = input.FlagSupplier.Value;
        if (input.FlagEndUser.HasValue) entity.FlagEndUser = input.FlagEndUser.Value;
        if (input.FlagShipper.HasValue) entity.FlagShipper = input.FlagShipper.Value;
        if (input.FlagBank.HasValue) entity.FlagBank = input.FlagBank.Value;
        if (input.FlagInsurrance.HasValue) entity.FlagInsurrance = input.FlagInsurrance.Value;
        if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;
        if (input.Remark != null) entity.Remark = input.Remark.Trim();
        entity.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        entity.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật khách hàng '{entity.CustomerName}'.", entity);
    }

    public async Task<(bool ok, string msg, int count)> DeleteAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn khách hàng nào.", 0);
        var items = await db.Customers.Where(x => ids.Contains(x.Id)).ToListAsync();
        if (items.Count == 0) return (false, "Không tìm thấy khách hàng để xóa.", 0);
        db.Customers.RemoveRange(items);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa {items.Count} khách hàng.", items.Count);
    }

    public async Task<(bool ok, string msg, int count)> SetActiveAsync(List<int> ids, bool active)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn khách hàng nào.", 0);
        var items = await db.Customers.Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var c in items) { c.FlagActive = active; c.UpdatedAt = DateTime.Now; }
        await db.SaveChangesAsync();
        return (true, active ? $"Đã kích hoạt {items.Count} khách hàng." : $"Đã ngừng giao dịch {items.Count} khách hàng.", items.Count);
    }

    public async Task<(bool ok, string msg, int added, int skipped)> ImportRowsAsync(List<CustomerUpsertInput> rows)
    {
        if (rows == null || rows.Count == 0) return (false, "Danh sách import trống.", 0, 0);
        int added = 0, skipped = 0;
        foreach (var r in rows)
        {
            var (ok, _, _) = await CreateAsync(r);
            if (ok) added++; else skipped++;
        }
        return (added > 0, $"Import khách hàng: thêm {added}, bỏ qua {skipped}.", added, skipped);
    }

    public async Task<byte[]> ExportCsvAsync(CustomerSearchFilter filter)
    {
        filter.Page = 0;
        filter.PageSize = 200;
        var page = await SearchAsync(filter);
        var sb = new StringBuilder();
        sb.AppendLine("CustomerCode,CustomerName,CustomerType,CustomerGrpCode,CustomerMobilePhone,ContactEmail,CustomerAddress,MST,RepresentName,FlagDealer,FlagSupplier,FlagEndUser,FlagShipper,FlagBank,FlagInsurrance,FlagActive");
        foreach (var c in page.Items)
        {
            sb.AppendLine(string.Join(",",
                CsvEsc(c.CustomerCode), CsvEsc(c.CustomerName), CsvEsc(c.CustomerType), CsvEsc(c.CustomerGrpCode),
                CsvEsc(c.CustomerMobilePhone), CsvEsc(c.ContactEmail ?? c.CustomerEmail), CsvEsc(c.CustomerAddress),
                CsvEsc(c.MST), CsvEsc(c.RepresentName),
                c.FlagDealer ? "1" : "0", c.FlagSupplier ? "1" : "0", c.FlagEndUser ? "1" : "0",
                c.FlagShipper ? "1" : "0", c.FlagBank ? "1" : "0", c.FlagInsurrance ? "1" : "0",
                c.FlagActive ? "1" : "0"));
        }
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    public byte[] ExportTemplateCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("CustomerCode,CustomerName,CustomerType,CustomerGrpCode,CustomerSourceCode,CustomerMobilePhone,ContactEmail,CustomerAddress,MST,RepresentName");
        sb.AppendLine("KH-MAU-01,Công ty TNHH Khách hàng Mẫu,DN,KH-DN,WEB,0901234567,kh@corp.vn,Hà Nội,0101234567,Nguyễn Văn Mẫu");
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    private async Task<(string? typeName, string? grpName, string? srcName)> ResolveLookupNamesAsync(
        string? typeCode, string? grpCode, string? srcCode)
    {
        string? tn = null, gn = null, sn = null;
        if (!string.IsNullOrWhiteSpace(typeCode))
            tn = (await db.CustomerTypeMasters.FirstOrDefaultAsync(x => x.CustomerType == typeCode.Trim()))?.CustomerTypeName;
        if (!string.IsNullOrWhiteSpace(grpCode))
            gn = (await db.CustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == grpCode.Trim()))?.CustomerGrpName;
        if (!string.IsNullOrWhiteSpace(srcCode))
            sn = (await db.CustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == srcCode.Trim()))?.CustomerSourceName;
        return (tn, gn, sn);
    }

    private static string CsvEsc(string? s)
        => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
