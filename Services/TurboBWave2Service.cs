using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

// ═══════════════════════════════════════════════════════════════════════
// DTOs & ViewModels cho Turbo-B Wave 2 (12 màn LoadData*, Sys_Access/ShowDetailData,
// Sys_Group/GetSysUser, Map_UserInNotifyType/BindDataMap_UserInNotifyType)
// ═══════════════════════════════════════════════════════════════════════

public class ContractTypeW2Input
{
    public string ContractType { get; set; } = "";
    public string ContractTypeName { get; set; } = "";
    public string? Description { get; set; }
    public string? NetworkID { get; set; }
    public string? BodyTemplate { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class ContractTypeW2PatchInput
{
    public string? ContractTypeName { get; set; }
    public string? Description { get; set; }
    public string? NetworkID { get; set; }
    public string? BodyTemplate { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class ProvinceInput
{
    public string ProvinceCode { get; set; } = "";
    public string ProvinceName { get; set; } = "";
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class ProvincePatchInput
{
    public string? ProvinceName { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class DistrictInput
{
    public string DistrictCode { get; set; } = "";
    public string ProvinceCode { get; set; } = "";
    public string DistrictName { get; set; } = "";
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class DistrictPatchInput
{
    public string? ProvinceCode { get; set; }
    public string? DistrictName { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class WardInput
{
    public string WardCode { get; set; } = "";
    public string ProvinceCode { get; set; } = "";
    public string DistrictCode { get; set; } = "";
    public string WardName { get; set; } = "";
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class WardPatchInput
{
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardName { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class AreaInput
{
    public string AreaCode { get; set; } = "";
    public string AreaName { get; set; } = "";
    public string? AreaCodeParent { get; set; }
    public string? AreaDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class AreaPatchInput
{
    public string? AreaName { get; set; }
    public string? AreaCodeParent { get; set; }
    public string? AreaDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class CustomerGroupW2Input
{
    public string CustomerGrpCode { get; set; } = "";
    public string CustomerGrpName { get; set; } = "";
    public string? CustomerGrpCodeParent { get; set; }
    public string? CustomerGrpDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class CustomerGroupW2PatchInput
{
    public string? CustomerGrpName { get; set; }
    public string? CustomerGrpCodeParent { get; set; }
    public string? CustomerGrpDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class CustomerSourceW2Input
{
    public string CustomerSourceCode { get; set; } = "";
    public string CustomerSourceName { get; set; } = "";
    public string? CustomerSourceCodeParent { get; set; }
    public string? CustomerSourceDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class CustomerSourceW2PatchInput
{
    public string? CustomerSourceName { get; set; }
    public string? CustomerSourceCodeParent { get; set; }
    public string? CustomerSourceDesc { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class GovIdTypeInput
{
    public string GovIDType { get; set; } = "";
    public string GovIDTypeName { get; set; } = "";
    public string? Remark { get; set; }
    public string? NetworkID { get; set; }
    public bool FlagActive { get; set; } = true;
    public string? Actor { get; set; }
}

public class GovIdTypePatchInput
{
    public string? GovIDTypeName { get; set; }
    public string? Remark { get; set; }
    public string? NetworkID { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class NotifyTypeInput
{
    public string NotifyType { get; set; } = "";
    public string NotifyDesc { get; set; } = "";
    public bool DefaultActive { get; set; }
    public string? Actor { get; set; }
}

public class NotifyMapCellInput
{
    public string UserCode { get; set; } = "";
    public string NotifyType { get; set; } = "";
    public string FlagNotify { get; set; } = "0";
}

public class SysAccessDetailVm
{
    public string ObjectCode { get; set; } = "";
    public SysObject? SelectedObject { get; set; }
    public List<SysObject> AllObjects { get; set; } = [];
    public List<SysAccess> Accesses { get; set; } = [];
    public List<SysGroup> AllGroups { get; set; } = [];
    public HashSet<string> AssignedGroupCodes { get; set; } = [];
}

public class SysGroupUsersVm
{
    public string GroupCode { get; set; } = "";
    public SysGroup? Group { get; set; }
    public List<SysGroup> AllGroups { get; set; } = [];
    public List<SysUser> AllUsers { get; set; } = [];
    public List<SysUserInGroup> UsersInGroup { get; set; } = [];
    public HashSet<string> AssignedUserCodes { get; set; } = [];
}

public class NotifyMatrixVm
{
    public string Keyword { get; set; } = "";
    public string Mst { get; set; } = "";
    public List<ManageNotify> Users { get; set; } = [];
    public List<NotifyTypeMaster> NotifyTypes { get; set; } = [];
    public List<UserInNotifyType> Mappings { get; set; } = [];
}

public interface ITurboBWave2Service
{
    // 1. LoadMst_ContractType
    Task<PagedResult<ContractType>> SearchContractTypesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<ContractType?> GetContractTypeAsync(string code);
    Task<(bool ok, string msg, ContractType? data)> CreateContractTypeAsync(ContractTypeW2Input input);
    Task<(bool ok, string msg, ContractType? data)> UpdateContractTypeAsync(string code, ContractTypeW2PatchInput input);
    Task<(bool ok, string msg)> DeleteContractTypeAsync(string code);

    // 2. LoadMst_Province
    Task<PagedResult<ProvinceMaster>> SearchProvincesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<ProvinceMaster?> GetProvinceAsync(string code);
    Task<(bool ok, string msg, ProvinceMaster? data)> CreateProvinceAsync(ProvinceInput input);
    Task<(bool ok, string msg, ProvinceMaster? data)> UpdateProvinceAsync(string code, ProvincePatchInput input);
    Task<(bool ok, string msg)> DeleteProvinceAsync(string code);

    // 3. LoadMst_District
    Task<PagedResult<DistrictMaster>> SearchDistrictsAsync(string? provinceCode, string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<DistrictMaster?> GetDistrictAsync(string code);
    Task<(bool ok, string msg, DistrictMaster? data)> CreateDistrictAsync(DistrictInput input);
    Task<(bool ok, string msg, DistrictMaster? data)> UpdateDistrictAsync(string code, DistrictPatchInput input);
    Task<(bool ok, string msg)> DeleteDistrictAsync(string code);

    // 4. LoadMst_Ward
    Task<PagedResult<WardMaster>> SearchWardsAsync(string? provinceCode, string? districtCode, string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<WardMaster?> GetWardAsync(string code);
    Task<(bool ok, string msg, WardMaster? data)> CreateWardAsync(WardInput input);
    Task<(bool ok, string msg, WardMaster? data)> UpdateWardAsync(string code, WardPatchInput input);
    Task<(bool ok, string msg)> DeleteWardAsync(string code);

    // 5. LoadMst_Area
    Task<PagedResult<AreaMaster>> SearchAreasAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<List<CustomerInArea>> GetCustomerInAreasAsync(string? customerCodeSys);
    Task<AreaMaster?> GetAreaAsync(string code);
    Task<(bool ok, string msg, AreaMaster? data)> CreateAreaAsync(AreaInput input);
    Task<(bool ok, string msg, AreaMaster? data)> UpdateAreaAsync(string code, AreaPatchInput input);
    Task<(bool ok, string msg)> DeleteAreaAsync(string code);

    // 6. LoadMst_Customer
    Task<PagedResult<Customer>> SearchCustomersLookupAsync(string? keyword, string? areaCode, bool? flagActive, int page = 0, int pageSize = 20);

    // 7. LoadMst_CustomerGroup
    Task<PagedResult<CustomerGroup>> SearchCustomerGroupsAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<CustomerGroup?> GetCustomerGroupAsync(string code);
    Task<(bool ok, string msg, CustomerGroup? data)> CreateCustomerGroupAsync(CustomerGroupW2Input input);
    Task<(bool ok, string msg, CustomerGroup? data)> UpdateCustomerGroupAsync(string code, CustomerGroupW2PatchInput input);
    Task<(bool ok, string msg)> DeleteCustomerGroupAsync(string code);

    // 8. LoadMst_CustomerSource
    Task<PagedResult<CustomerSource>> SearchCustomerSourcesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<CustomerSource?> GetCustomerSourceAsync(string code);
    Task<(bool ok, string msg, CustomerSource? data)> CreateCustomerSourceAsync(CustomerSourceW2Input input);
    Task<(bool ok, string msg, CustomerSource? data)> UpdateCustomerSourceAsync(string code, CustomerSourceW2PatchInput input);
    Task<(bool ok, string msg)> DeleteCustomerSourceAsync(string code);

    // 9. LoadMst_GovIDType
    Task<PagedResult<GovIdTypeMaster>> SearchGovIdTypesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20);
    Task<GovIdTypeMaster?> GetGovIdTypeAsync(string code);
    Task<(bool ok, string msg, GovIdTypeMaster? data)> CreateGovIdTypeAsync(GovIdTypeInput input);
    Task<(bool ok, string msg, GovIdTypeMaster? data)> UpdateGovIdTypeAsync(string code, GovIdTypePatchInput input);
    Task<(bool ok, string msg)> DeleteGovIdTypeAsync(string code);

    // 10. Sys_Access/ShowDetailData
    Task<SysAccessDetailVm> GetSysAccessDetailDataAsync(string? objectCode, string? keyword = null);
    Task<(bool ok, string msg, List<SysAccess> data)> SaveGroupsForObjectAsync(string objectCode, List<string> groupCodes, string actor, List<string>? visibleGroupCodes = null);

    // 11. Sys_Group/GetSysUser
    Task<SysGroupUsersVm> GetSysGroupUsersAsync(string? groupCode, string? keyword = null);
    Task<(bool ok, string msg, List<SysUserInGroup> data)> SaveUserInGroupAsync(string groupCode, List<string> userCodes, string? mst, string actor, List<string>? visibleUserCodes = null, bool scoped = false);

    // 12. Map_UserInNotifyType/BindDataMap_UserInNotifyType
    Task<NotifyMatrixVm> GetNotifyMatrixAsync(string? keyword, string? mst);
    Task<(bool ok, string msg, int count)> SaveNotifyMatrixAsync(List<NotifyMapCellInput> cells, string actor);
    Task<(bool ok, string msg, NotifyTypeMaster? data)> UpsertNotifyTypeAsync(NotifyTypeInput input);
}

public class TurboBWave2Service(AppDbContext db, ITenantContext tenant) : ITurboBWave2Service
{
    private static string EscapeLike(string s) => s
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_");

    private static string NormCode(string? s) => (s ?? "").Trim().ToUpperInvariant();
    private string OrgStr() => tenant.OrgId.ToString();

    // ── 1. LoadMst_ContractType ─────────────────────────────────────────
    public async Task<PagedResult<ContractType>> SearchContractTypesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.ContractTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => (x.Code != null && EF.Functions.Like(x.Code, p, "\\"))
                          || EF.Functions.Like(x.Name, p, "\\")
                          || (x.Description != null && EF.Functions.Like(x.Description, p, "\\")));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.Code ?? "").ThenBy(x => x.Name).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<ContractType>(items, total, page, pageSize);
    }

    public async Task<ContractType?> GetContractTypeAsync(string code)
    {
        var k = NormCode(code);
        return await db.ContractTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Code != null && x.Code == k);
    }

    public async Task<(bool ok, string msg, ContractType? data)> CreateContractTypeAsync(ContractTypeW2Input input)
    {
        var code = NormCode(input.ContractType);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.ContractTypeName))
            return (false, "Mã loại hợp đồng và Tên loại hợp đồng là bắt buộc.", null);
        if (await db.ContractTypes.AnyAsync(x => x.Code != null && x.Code == code))
            return (false, $"Mã loại hợp đồng '{code}' đã tồn tại.", null);

        var row = new ContractType
        {
            Code = code,
            Name = input.ContractTypeName.Trim(),
            Description = input.Description?.Trim(),
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
            OrgID = OrgStr(),
            BodyTemplate = input.BodyTemplate,
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.ContractTypes.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm loại hợp đồng '{code}'.", row);
    }

    public async Task<(bool ok, string msg, ContractType? data)> UpdateContractTypeAsync(string code, ContractTypeW2PatchInput input)
    {
        var k = NormCode(code);
        var row = await db.ContractTypes.FirstOrDefaultAsync(x => x.Code != null && x.Code == k);
        if (row == null) return (false, $"Không tìm thấy loại hợp đồng '{code}'.", null);

        if (input.ContractTypeName != null) row.Name = input.ContractTypeName.Trim();
        if (input.Description != null) row.Description = input.Description.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.BodyTemplate != null) row.BodyTemplate = input.BodyTemplate;
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.OrgID ??= OrgStr();
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật loại hợp đồng '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteContractTypeAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.ContractTypes.FirstOrDefaultAsync(x => x.Code != null && x.Code == k);
        if (row == null) return (false, $"Không tìm thấy loại hợp đồng '{code}'.");
        if (await db.Contracts.AnyAsync(c => c.TypeId == row.Id || (c.TContractCode != null && c.TContractCode == k)))
            return (false, $"Mst_ContractType_Delete_ContractTypeUsed: Không thể xóa loại hợp đồng '{k}' vì đang được sử dụng trong hợp đồng.");
        db.ContractTypes.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa loại hợp đồng '{k}'.");
    }

    // ── 2. LoadMst_Province ─────────────────────────────────────────────
    public async Task<PagedResult<ProvinceMaster>> SearchProvincesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.ProvinceMasters.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.ProvinceCode, p, "\\") || EF.Functions.Like(x.ProvinceName, p, "\\"));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.ProvinceCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<ProvinceMaster>(items, total, page, pageSize);
    }

    public async Task<ProvinceMaster?> GetProvinceAsync(string code)
    {
        var k = NormCode(code);
        return await db.ProvinceMasters.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == k);
    }

    public async Task<(bool ok, string msg, ProvinceMaster? data)> CreateProvinceAsync(ProvinceInput input)
    {
        var code = NormCode(input.ProvinceCode);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.ProvinceName))
            return (false, "Mã Tỉnh/TP và Tên Tỉnh/TP là bắt buộc.", null);
        if (await db.ProvinceMasters.AnyAsync(x => x.ProvinceCode == code))
            return (false, $"Mã Tỉnh/TP '{code}' đã tồn tại.", null);

        var row = new ProvinceMaster
        {
            ProvinceCode = code,
            ProvinceName = input.ProvinceName.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.ProvinceMasters.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm Tỉnh/TP '{code}'.", row);
    }

    public async Task<(bool ok, string msg, ProvinceMaster? data)> UpdateProvinceAsync(string code, ProvincePatchInput input)
    {
        var k = NormCode(code);
        var row = await db.ProvinceMasters.FirstOrDefaultAsync(x => x.ProvinceCode == k);
        if (row == null) return (false, $"Không tìm thấy Tỉnh/TP '{code}'.", null);
        if (input.ProvinceName != null) row.ProvinceName = input.ProvinceName.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật Tỉnh/TP '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteProvinceAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.ProvinceMasters.FirstOrDefaultAsync(x => x.ProvinceCode == k);
        if (row == null) return (false, $"Không tìm thấy Tỉnh/TP '{code}'.");
        db.ProvinceMasters.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa Tỉnh/TP '{k}'.");
    }

    // ── 3. LoadMst_District ─────────────────────────────────────────────
    public async Task<PagedResult<DistrictMaster>> SearchDistrictsAsync(string? provinceCode, string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.DistrictMasters.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = NormCode(provinceCode);
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.DistrictCode, p, "\\") || EF.Functions.Like(x.DistrictName, p, "\\"));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<DistrictMaster>(items, total, page, pageSize);
    }

    public async Task<DistrictMaster?> GetDistrictAsync(string code)
    {
        var k = NormCode(code);
        return await db.DistrictMasters.AsNoTracking().FirstOrDefaultAsync(x => x.DistrictCode == k);
    }

    public async Task<(bool ok, string msg, DistrictMaster? data)> CreateDistrictAsync(DistrictInput input)
    {
        var code = NormCode(input.DistrictCode);
        var prov = NormCode(input.ProvinceCode);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(prov) || string.IsNullOrWhiteSpace(input.DistrictName))
            return (false, "Mã Quận/Huyện, Mã Tỉnh/TP và Tên Quận/Huyện là bắt buộc.", null);
        if (await db.DistrictMasters.AnyAsync(x => x.DistrictCode == code))
            return (false, $"Mã Quận/Huyện '{code}' đã tồn tại.", null);
        var provRow = await db.ProvinceMasters.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == prov && x.FlagActive);
        if (provRow == null)
            return (false, $"Mã Tỉnh/TP '{prov}' không tồn tại hoặc đang ngừng hoạt động.", null);

        var row = new DistrictMaster
        {
            DistrictCode = code,
            ProvinceCode = prov,
            DistrictName = input.DistrictName.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.DistrictMasters.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm Quận/Huyện '{code}'.", row);
    }

    public async Task<(bool ok, string msg, DistrictMaster? data)> UpdateDistrictAsync(string code, DistrictPatchInput input)
    {
        var k = NormCode(code);
        var row = await db.DistrictMasters.FirstOrDefaultAsync(x => x.DistrictCode == k);
        if (row == null) return (false, $"Không tìm thấy Quận/Huyện '{code}'.", null);
        if (input.ProvinceCode != null)
        {
            var prov = NormCode(input.ProvinceCode);
            var provRow = await db.ProvinceMasters.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == prov && x.FlagActive);
            if (provRow == null)
                return (false, $"Mã Tỉnh/TP '{prov}' không tồn tại hoặc đang ngừng hoạt động.", null);
            row.ProvinceCode = prov;
        }
        if (input.DistrictName != null) row.DistrictName = input.DistrictName.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật Quận/Huyện '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteDistrictAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.DistrictMasters.FirstOrDefaultAsync(x => x.DistrictCode == k);
        if (row == null) return (false, $"Không tìm thấy Quận/Huyện '{code}'.");
        db.DistrictMasters.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa Quận/Huyện '{k}'.");
    }

    // ── 4. LoadMst_Ward ─────────────────────────────────────────────────
    public async Task<PagedResult<WardMaster>> SearchWardsAsync(string? provinceCode, string? districtCode, string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.WardMasters.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = NormCode(provinceCode);
            q = q.Where(x => x.ProvinceCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(districtCode))
        {
            var dc = NormCode(districtCode);
            q = q.Where(x => x.DistrictCode == dc);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.WardCode, p, "\\") || EF.Functions.Like(x.WardName, p, "\\"));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).ThenBy(x => x.WardCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<WardMaster>(items, total, page, pageSize);
    }

    public async Task<WardMaster?> GetWardAsync(string code)
    {
        var k = NormCode(code);
        return await db.WardMasters.AsNoTracking().FirstOrDefaultAsync(x => x.WardCode == k);
    }

    public async Task<(bool ok, string msg, WardMaster? data)> CreateWardAsync(WardInput input)
    {
        var code = NormCode(input.WardCode);
        var prov = NormCode(input.ProvinceCode);
        var dist = NormCode(input.DistrictCode);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(prov) || string.IsNullOrWhiteSpace(dist) || string.IsNullOrWhiteSpace(input.WardName))
            return (false, "Mã Phường/Xã, Mã Tỉnh/TP, Mã Quận/Huyện và Tên Phường/Xã là bắt buộc.", null);
        if (await db.WardMasters.AnyAsync(x => x.WardCode == code))
            return (false, $"Mã Phường/Xã '{code}' đã tồn tại.", null);
        if (!await db.ProvinceMasters.AsNoTracking().AnyAsync(x => x.ProvinceCode == prov && x.FlagActive))
            return (false, $"Mã Tỉnh/TP '{prov}' không tồn tại hoặc đang ngừng hoạt động.", null);
        var distRow = await db.DistrictMasters.AsNoTracking().FirstOrDefaultAsync(x => x.DistrictCode == dist && x.FlagActive);
        if (distRow == null || !string.Equals(distRow.ProvinceCode, prov, StringComparison.OrdinalIgnoreCase))
            return (false, $"Mã Quận/Huyện '{dist}' không tồn tại hoặc không thuộc Tỉnh/TP '{prov}'.", null);

        var row = new WardMaster
        {
            WardCode = code,
            ProvinceCode = prov,
            DistrictCode = dist,
            WardName = input.WardName.Trim(),
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.WardMasters.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm Phường/Xã '{code}'.", row);
    }

    public async Task<(bool ok, string msg, WardMaster? data)> UpdateWardAsync(string code, WardPatchInput input)
    {
        var k = NormCode(code);
        var row = await db.WardMasters.FirstOrDefaultAsync(x => x.WardCode == k);
        if (row == null) return (false, $"Không tìm thấy Phường/Xã '{code}'.", null);
        var targetProv = input.ProvinceCode != null ? NormCode(input.ProvinceCode) : row.ProvinceCode;
        var targetDist = input.DistrictCode != null ? NormCode(input.DistrictCode) : row.DistrictCode;
        if (input.ProvinceCode != null || input.DistrictCode != null)
        {
            if (!await db.ProvinceMasters.AsNoTracking().AnyAsync(x => x.ProvinceCode == targetProv && x.FlagActive))
                return (false, $"Mã Tỉnh/TP '{targetProv}' không tồn tại hoặc đang ngừng hoạt động.", null);
            var distRow = await db.DistrictMasters.AsNoTracking().FirstOrDefaultAsync(x => x.DistrictCode == targetDist && x.FlagActive);
            if (distRow == null || !string.Equals(distRow.ProvinceCode, targetProv, StringComparison.OrdinalIgnoreCase))
                return (false, $"Mã Quận/Huyện '{targetDist}' không tồn tại hoặc không thuộc Tỉnh/TP '{targetProv}'.", null);
            row.ProvinceCode = targetProv;
            row.DistrictCode = targetDist;
        }
        if (input.WardName != null) row.WardName = input.WardName.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật Phường/Xã '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteWardAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.WardMasters.FirstOrDefaultAsync(x => x.WardCode == k);
        if (row == null) return (false, $"Không tìm thấy Phường/Xã '{code}'.");
        db.WardMasters.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa Phường/Xã '{k}'.");
    }

    // ── 5. LoadMst_Area ─────────────────────────────────────────────────
    public async Task<PagedResult<AreaMaster>> SearchAreasAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.AreaMasters.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.AreaCode, p, "\\")
                          || EF.Functions.Like(x.AreaName, p, "\\")
                          || (x.AreaDesc != null && EF.Functions.Like(x.AreaDesc, p, "\\")));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.AreaBUPattern ?? x.AreaCode).ThenBy(x => x.AreaCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<AreaMaster>(items, total, page, pageSize);
    }

    public async Task<List<CustomerInArea>> GetCustomerInAreasAsync(string? customerCodeSys)
    {
        if (string.IsNullOrWhiteSpace(customerCodeSys)) return [];
        var k = customerCodeSys.Trim();
        return await db.CustomerInAreas.AsNoTracking()
            .Where(x => x.CustomerCodeSys == k)
            .OrderBy(x => x.AreaCode)
            .ToListAsync();
    }

    public async Task<AreaMaster?> GetAreaAsync(string code)
    {
        var k = NormCode(code);
        return await db.AreaMasters.AsNoTracking().FirstOrDefaultAsync(x => x.AreaCode == k);
    }

    public async Task<(bool ok, string msg, AreaMaster? data)> CreateAreaAsync(AreaInput input)
    {
        var code = NormCode(input.AreaCode);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.AreaName))
            return (false, "Mã khu vực và Tên khu vực là bắt buộc.", null);
        if (await db.AreaMasters.AnyAsync(x => x.AreaCode == code))
            return (false, $"Mã khu vực '{code}' đã tồn tại.", null);

        var parentCode = string.IsNullOrWhiteSpace(input.AreaCodeParent) ? null : NormCode(input.AreaCodeParent);
        int level = 0;
        string pattern = code;
        if (parentCode != null)
        {
            if (string.Equals(parentCode, code, StringComparison.OrdinalIgnoreCase))
                return (false, $"Khu vực cha '{parentCode}' không thể trùng với chính '{code}'.", null);
            var parent = await db.AreaMasters.AsNoTracking().FirstOrDefaultAsync(x => x.AreaCode == parentCode);
            if (parent == null)
                return (false, $"Mã khu vực cha '{parentCode}' không tồn tại.", null);
            level = parent.AreaLevel + 1;
            pattern = string.IsNullOrWhiteSpace(parent.AreaBUPattern) ? $"{parent.AreaCode}/{code}" : $"{parent.AreaBUPattern}/{code}";
        }

        var row = new AreaMaster
        {
            OrgID = OrgStr(),
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
            AreaCode = code,
            AreaCodeParent = parentCode,
            AreaBUCode = code,
            AreaBUPattern = pattern,
            AreaLevel = level,
            AreaName = input.AreaName.Trim(),
            AreaDesc = input.AreaDesc?.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.AreaMasters.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm khu vực '{code}'.", row);
    }

    public async Task<(bool ok, string msg, AreaMaster? data)> UpdateAreaAsync(string code, AreaPatchInput input)
    {
        var k = NormCode(code);
        var row = await db.AreaMasters.FirstOrDefaultAsync(x => x.AreaCode == k);
        if (row == null) return (false, $"Không tìm thấy khu vực '{code}'.", null);

        if (input.AreaName != null) row.AreaName = input.AreaName.Trim();
        if (input.AreaDesc != null) row.AreaDesc = input.AreaDesc.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.AreaCodeParent != null)
        {
            var pCode = string.IsNullOrWhiteSpace(input.AreaCodeParent) ? null : NormCode(input.AreaCodeParent);
            if (pCode == null)
            {
                row.AreaCodeParent = null;
                row.AreaLevel = 0;
                row.AreaBUPattern = row.AreaCode;
            }
            else
            {
                if (string.Equals(pCode, k, StringComparison.OrdinalIgnoreCase))
                    return (false, $"Khu vực cha '{pCode}' không thể trùng với chính '{k}'.", null);
                var allAreas = await db.AreaMasters.AsNoTracking().ToDictionaryAsync(x => x.AreaCode, StringComparer.OrdinalIgnoreCase);
                if (!allAreas.TryGetValue(pCode, out var parent))
                    return (false, $"Mã khu vực cha '{pCode}' không tồn tại.", null);
                var cur = pCode;
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { k };
                while (!string.IsNullOrEmpty(cur))
                {
                    if (!seen.Add(cur))
                        return (false, $"Phát hiện vòng lặp phân cấp khu vực khi chọn cha '{pCode}' cho '{k}'.", null);
                    cur = allAreas.TryGetValue(cur, out var anc) ? anc.AreaCodeParent : null;
                }
                row.AreaCodeParent = pCode;
                row.AreaLevel = parent.AreaLevel + 1;
                row.AreaBUPattern = string.IsNullOrWhiteSpace(parent.AreaBUPattern) ? $"{pCode}/{row.AreaCode}" : $"{parent.AreaBUPattern}/{row.AreaCode}";
            }
        }
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật khu vực '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteAreaAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.AreaMasters.FirstOrDefaultAsync(x => x.AreaCode == k);
        if (row == null) return (false, $"Không tìm thấy khu vực '{code}'.");
        db.AreaMasters.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa khu vực '{k}'.");
    }

    // ── 6. LoadMst_Customer ─────────────────────────────────────────────
    public async Task<PagedResult<Customer>> SearchCustomersLookupAsync(string? keyword, string? areaCode, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.Customers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(areaCode))
        {
            var ac = NormCode(areaCode);
            q = q.Where(x => x.AreaCode != null && x.AreaCode == ac);
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.CustomerCode, p, "\\")
                          || EF.Functions.Like(x.CustomerCodeSys, p, "\\")
                          || EF.Functions.Like(x.CustomerName, p, "\\")
                          || (x.ContactPhone != null && EF.Functions.Like(x.ContactPhone, p, "\\"))
                          || (x.ContactEmail != null && EF.Functions.Like(x.ContactEmail, p, "\\")));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.CustomerCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Customer>(items, total, page, pageSize);
    }

    // ── 7. LoadMst_CustomerGroup ────────────────────────────────────────
    public async Task<PagedResult<CustomerGroup>> SearchCustomerGroupsAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.CustomerGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.CustomerGrpCode, p, "\\")
                          || EF.Functions.Like(x.CustomerGrpName, p, "\\")
                          || (x.CustomerGrpDesc != null && EF.Functions.Like(x.CustomerGrpDesc, p, "\\")));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.CustomerGrpBUPattern ?? x.CustomerGrpCode).ThenBy(x => x.CustomerGrpCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<CustomerGroup>(items, total, page, pageSize);
    }

    public async Task<CustomerGroup?> GetCustomerGroupAsync(string code)
    {
        var k = NormCode(code);
        return await db.CustomerGroups.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerGrpCode == k);
    }

    public async Task<(bool ok, string msg, CustomerGroup? data)> CreateCustomerGroupAsync(CustomerGroupW2Input input)
    {
        var code = NormCode(input.CustomerGrpCode);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.CustomerGrpName))
            return (false, "Mã nhóm khách hàng và Tên nhóm khách hàng là bắt buộc.", null);
        if (await db.CustomerGroups.AnyAsync(x => x.CustomerGrpCode == code))
            return (false, $"Mã nhóm khách hàng '{code}' đã tồn tại.", null);

        var parentCode = string.IsNullOrWhiteSpace(input.CustomerGrpCodeParent) ? null : NormCode(input.CustomerGrpCodeParent);
        int level = 0;
        string pattern = code;
        if (parentCode != null)
        {
            if (string.Equals(parentCode, code, StringComparison.OrdinalIgnoreCase))
                return (false, $"Nhóm khách hàng cha '{parentCode}' không thể trùng với chính '{code}'.", null);
            var parent = await db.CustomerGroups.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerGrpCode == parentCode);
            if (parent == null)
                return (false, $"Mã nhóm khách hàng cha '{parentCode}' không tồn tại.", null);
            level = parent.CustomerGrpLevel + 1;
            pattern = string.IsNullOrWhiteSpace(parent.CustomerGrpBUPattern) ? $"{parent.CustomerGrpCode}/{code}" : $"{parent.CustomerGrpBUPattern}/{code}";
        }

        var row = new CustomerGroup
        {
            OrgID = OrgStr(),
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
            CustomerGrpCode = code,
            CustomerGrpCodeParent = parentCode,
            CustomerGrpBUCode = code,
            CustomerGrpBUPattern = pattern,
            CustomerGrpLevel = level,
            CustomerGrpName = input.CustomerGrpName.Trim(),
            CustomerGrpDesc = input.CustomerGrpDesc?.Trim(),
            CodeGuid = Guid.NewGuid().ToString("N"),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.CustomerGroups.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm nhóm khách hàng '{code}'.", row);
    }

    public async Task<(bool ok, string msg, CustomerGroup? data)> UpdateCustomerGroupAsync(string code, CustomerGroupW2PatchInput input)
    {
        var k = NormCode(code);
        var row = await db.CustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == k);
        if (row == null) return (false, $"Không tìm thấy nhóm khách hàng '{code}'.", null);

        if (input.CustomerGrpName != null) row.CustomerGrpName = input.CustomerGrpName.Trim();
        if (input.CustomerGrpDesc != null) row.CustomerGrpDesc = input.CustomerGrpDesc.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.CustomerGrpCodeParent != null)
        {
            var pCode = string.IsNullOrWhiteSpace(input.CustomerGrpCodeParent) ? null : NormCode(input.CustomerGrpCodeParent);
            if (pCode == null)
            {
                row.CustomerGrpCodeParent = null;
                row.CustomerGrpLevel = 0;
                row.CustomerGrpBUPattern = row.CustomerGrpCode;
            }
            else
            {
                if (string.Equals(pCode, k, StringComparison.OrdinalIgnoreCase))
                    return (false, $"Nhóm khách hàng cha '{pCode}' không thể trùng với chính '{k}'.", null);
                var allGroups = await db.CustomerGroups.AsNoTracking().ToDictionaryAsync(x => x.CustomerGrpCode, StringComparer.OrdinalIgnoreCase);
                if (!allGroups.TryGetValue(pCode, out var parent))
                    return (false, $"Mã nhóm khách hàng cha '{pCode}' không tồn tại.", null);
                var cur = pCode;
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { k };
                while (!string.IsNullOrEmpty(cur))
                {
                    if (!seen.Add(cur))
                        return (false, $"Phát hiện vòng lặp phân cấp nhóm khách hàng khi chọn cha '{pCode}' cho '{k}'.", null);
                    cur = allGroups.TryGetValue(cur, out var anc) ? anc.CustomerGrpCodeParent : null;
                }
                row.CustomerGrpCodeParent = pCode;
                row.CustomerGrpLevel = parent.CustomerGrpLevel + 1;
                row.CustomerGrpBUPattern = string.IsNullOrWhiteSpace(parent.CustomerGrpBUPattern) ? $"{pCode}/{row.CustomerGrpCode}" : $"{parent.CustomerGrpBUPattern}/{row.CustomerGrpCode}";
            }
        }
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật nhóm khách hàng '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteCustomerGroupAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.CustomerGroups.FirstOrDefaultAsync(x => x.CustomerGrpCode == k);
        if (row == null) return (false, $"Không tìm thấy nhóm khách hàng '{code}'.");
        db.CustomerGroups.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa nhóm khách hàng '{k}'.");
    }

    // ── 8. LoadMst_CustomerSource ───────────────────────────────────────
    public async Task<PagedResult<CustomerSource>> SearchCustomerSourcesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.CustomerSources.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.CustomerSourceCode, p, "\\")
                          || EF.Functions.Like(x.CustomerSourceName, p, "\\")
                          || (x.CustomerSourceDesc != null && EF.Functions.Like(x.CustomerSourceDesc, p, "\\")));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.CustomerSourceBUPattern ?? x.CustomerSourceCode).ThenBy(x => x.CustomerSourceCode).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<CustomerSource>(items, total, page, pageSize);
    }

    public async Task<CustomerSource?> GetCustomerSourceAsync(string code)
    {
        var k = NormCode(code);
        return await db.CustomerSources.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerSourceCode == k);
    }

    public async Task<(bool ok, string msg, CustomerSource? data)> CreateCustomerSourceAsync(CustomerSourceW2Input input)
    {
        var code = NormCode(input.CustomerSourceCode);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.CustomerSourceName))
            return (false, "Mã nguồn khách hàng và Tên nguồn khách hàng là bắt buộc.", null);
        if (await db.CustomerSources.AnyAsync(x => x.CustomerSourceCode == code))
            return (false, $"Mã nguồn khách hàng '{code}' đã tồn tại.", null);

        var parentCode = string.IsNullOrWhiteSpace(input.CustomerSourceCodeParent) ? null : NormCode(input.CustomerSourceCodeParent);
        int level = 0;
        string pattern = code;
        if (parentCode != null)
        {
            if (string.Equals(parentCode, code, StringComparison.OrdinalIgnoreCase))
                return (false, $"Nguồn khách hàng cha '{parentCode}' không thể trùng với chính '{code}'.", null);
            var parent = await db.CustomerSources.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerSourceCode == parentCode);
            if (parent == null)
                return (false, $"Mã nguồn khách hàng cha '{parentCode}' không tồn tại.", null);
            level = parent.CustomerSourceLevel + 1;
            pattern = string.IsNullOrWhiteSpace(parent.CustomerSourceBUPattern) ? $"{parent.CustomerSourceCode}/{code}" : $"{parent.CustomerSourceBUPattern}/{code}";
        }

        var row = new CustomerSource
        {
            OrgID = OrgStr(),
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
            CustomerSourceCode = code,
            CustomerSourceCodeParent = parentCode,
            CustomerSourceBUCode = code,
            CustomerSourceBUPattern = pattern,
            CustomerSourceLevel = level,
            CustomerSourceName = input.CustomerSourceName.Trim(),
            CustomerSourceDesc = input.CustomerSourceDesc?.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.CustomerSources.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm nguồn khách hàng '{code}'.", row);
    }

    public async Task<(bool ok, string msg, CustomerSource? data)> UpdateCustomerSourceAsync(string code, CustomerSourceW2PatchInput input)
    {
        var k = NormCode(code);
        var row = await db.CustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == k);
        if (row == null) return (false, $"Không tìm thấy nguồn khách hàng '{code}'.", null);

        if (input.CustomerSourceName != null) row.CustomerSourceName = input.CustomerSourceName.Trim();
        if (input.CustomerSourceDesc != null) row.CustomerSourceDesc = input.CustomerSourceDesc.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.CustomerSourceCodeParent != null)
        {
            var pCode = string.IsNullOrWhiteSpace(input.CustomerSourceCodeParent) ? null : NormCode(input.CustomerSourceCodeParent);
            if (pCode == null)
            {
                row.CustomerSourceCodeParent = null;
                row.CustomerSourceLevel = 0;
                row.CustomerSourceBUPattern = row.CustomerSourceCode;
            }
            else
            {
                if (string.Equals(pCode, k, StringComparison.OrdinalIgnoreCase))
                    return (false, $"Nguồn khách hàng cha '{pCode}' không thể trùng với chính '{k}'.", null);
                var allSources = await db.CustomerSources.AsNoTracking().ToDictionaryAsync(x => x.CustomerSourceCode, StringComparer.OrdinalIgnoreCase);
                if (!allSources.TryGetValue(pCode, out var parent))
                    return (false, $"Mã nguồn khách hàng cha '{pCode}' không tồn tại.", null);
                var cur = pCode;
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { k };
                while (!string.IsNullOrEmpty(cur))
                {
                    if (!seen.Add(cur))
                        return (false, $"Phát hiện vòng lặp phân cấp nguồn khách hàng khi chọn cha '{pCode}' cho '{k}'.", null);
                    cur = allSources.TryGetValue(cur, out var anc) ? anc.CustomerSourceCodeParent : null;
                }
                row.CustomerSourceCodeParent = pCode;
                row.CustomerSourceLevel = parent.CustomerSourceLevel + 1;
                row.CustomerSourceBUPattern = string.IsNullOrWhiteSpace(parent.CustomerSourceBUPattern) ? $"{pCode}/{row.CustomerSourceCode}" : $"{parent.CustomerSourceBUPattern}/{row.CustomerSourceCode}";
            }
        }
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật nguồn khách hàng '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteCustomerSourceAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.CustomerSources.FirstOrDefaultAsync(x => x.CustomerSourceCode == k);
        if (row == null) return (false, $"Không tìm thấy nguồn khách hàng '{code}'.");
        db.CustomerSources.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa nguồn khách hàng '{k}'.");
    }

    // ── 9. LoadMst_GovIDType ────────────────────────────────────────────
    public async Task<PagedResult<GovIdTypeMaster>> SearchGovIdTypesAsync(string? keyword, bool? flagActive, int page = 0, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        page = Math.Max(0, page);
        var q = db.GovIdTypeMasters.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.GovIDType, p, "\\")
                          || EF.Functions.Like(x.GovIDTypeName, p, "\\")
                          || (x.Remark != null && EF.Functions.Like(x.Remark, p, "\\")));
        }
        if (flagActive.HasValue) q = q.Where(x => x.FlagActive == flagActive.Value);
        var total = await q.CountAsync();
        var items = await q.AsNoTracking().OrderBy(x => x.GovIDType).Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<GovIdTypeMaster>(items, total, page, pageSize);
    }

    public async Task<GovIdTypeMaster?> GetGovIdTypeAsync(string code)
    {
        var k = NormCode(code);
        return await db.GovIdTypeMasters.AsNoTracking().FirstOrDefaultAsync(x => x.GovIDType == k);
    }

    public async Task<(bool ok, string msg, GovIdTypeMaster? data)> CreateGovIdTypeAsync(GovIdTypeInput input)
    {
        var code = NormCode(input.GovIDType);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.GovIDTypeName))
            return (false, "Mã loại giấy tờ và Tên loại giấy tờ là bắt buộc.", null);
        if (await db.GovIdTypeMasters.AnyAsync(x => x.GovIDType == code))
            return (false, $"Mã loại giấy tờ '{code}' đã tồn tại.", null);

        var row = new GovIdTypeMaster
        {
            GovIDType = code,
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
            GovIDTypeName = input.GovIDTypeName.Trim(),
            Remark = input.Remark?.Trim(),
            FlagActive = input.FlagActive,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = input.Actor ?? "system"
        };
        db.GovIdTypeMasters.Add(row);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm loại giấy tờ '{code}'.", row);
    }

    public async Task<(bool ok, string msg, GovIdTypeMaster? data)> UpdateGovIdTypeAsync(string code, GovIdTypePatchInput input)
    {
        var k = NormCode(code);
        var row = await db.GovIdTypeMasters.FirstOrDefaultAsync(x => x.GovIDType == k);
        if (row == null) return (false, $"Không tìm thấy loại giấy tờ '{code}'.", null);
        if (input.GovIDTypeName != null) row.GovIDTypeName = input.GovIDTypeName.Trim();
        if (input.Remark != null) row.Remark = input.Remark.Trim();
        if (input.NetworkID != null) row.NetworkID = input.NetworkID.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = input.Actor ?? "system";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật loại giấy tờ '{k}'.", row);
    }

    public async Task<(bool ok, string msg)> DeleteGovIdTypeAsync(string code)
    {
        var k = NormCode(code);
        var row = await db.GovIdTypeMasters.FirstOrDefaultAsync(x => x.GovIDType == k);
        if (row == null) return (false, $"Không tìm thấy loại giấy tờ '{code}'.");
        db.GovIdTypeMasters.Remove(row);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa loại giấy tờ '{k}'.");
    }

    // ── 10. Sys_Access / ShowDetailData ─────────────────────────────────
    public async Task<SysAccessDetailVm> GetSysAccessDetailDataAsync(string? objectCode, string? keyword = null)
    {
        var allObjects = await db.SysObjects.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.ObjectType).ThenBy(x => x.ObjectCode).ToListAsync();
        var code = string.IsNullOrWhiteSpace(objectCode)
            ? (allObjects.FirstOrDefault()?.ObjectCode ?? "MENU_QL_HOP_DONG")
            : NormCode(objectCode);

        var selectedObj = allObjects.FirstOrDefault(x => x.ObjectCode == code);
        // Lấy toàn bộ nhóm đang được gán TRƯỚC khi lọc keyword để không bỏ tick nhóm ẩn gây wipe quyền khi Lưu
        var allAssignedGroupCodes = await db.SysAccesses.AsNoTracking()
            .Where(x => x.ObjectCode == code)
            .Select(x => x.GroupCode)
            .ToListAsync();
        var q = db.SysAccesses.AsNoTracking().Where(x => x.ObjectCode == code);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            q = q.Where(x => EF.Functions.Like(x.GroupCode, p, "\\"));
        }
        var accesses = await q.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        var allGroups = await db.SysGroups.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.GroupCode).ToListAsync();

        return new SysAccessDetailVm
        {
            ObjectCode = code,
            SelectedObject = selectedObj,
            AllObjects = allObjects,
            Accesses = accesses,
            AllGroups = allGroups,
            AssignedGroupCodes = allAssignedGroupCodes.ToHashSet(StringComparer.OrdinalIgnoreCase)
        };
    }

    public async Task<(bool ok, string msg, List<SysAccess> data)> SaveGroupsForObjectAsync(
        string objectCode, List<string> groupCodes, string actor, List<string>? visibleGroupCodes = null)
    {
        var objCode = NormCode(objectCode);
        var obj = await db.SysObjects.AsNoTracking().FirstOrDefaultAsync(x => x.ObjectCode == objCode);
        if (obj == null) return (false, $"Không tìm thấy đối tượng '{objectCode}'.", []);

        var normalizedGroups = groupCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(NormCode).Distinct().ToList();
        if (normalizedGroups.Count > 0)
        {
            var validGroups = await db.SysGroups.AsNoTracking()
                .Where(x => normalizedGroups.Contains(x.GroupCode))
                .Select(x => x.GroupCode)
                .ToListAsync();
            var validSet = validGroups.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = normalizedGroups.FirstOrDefault(g => !validSet.Contains(g));
            if (missing != null)
                return (false, $"Nhóm quyền '{missing}' không tồn tại trong hệ thống.", []);
        }

        var scopeSet = visibleGroupCodes != null && visibleGroupCodes.Count > 0
            ? visibleGroupCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(NormCode).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : null;

        var existing = await db.SysAccesses.Where(x => x.ObjectCode == objCode).ToListAsync();
        var existingGroups = existing.Select(x => x.GroupCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toRemove = scopeSet == null
            ? existing
            : existing.Where(x => scopeSet.Contains(x.GroupCode)).ToList();
        db.SysAccesses.RemoveRange(toRemove);

        var groupsToInsert = scopeSet == null
            ? normalizedGroups
            : normalizedGroups.Where(g => scopeSet.Contains(g) || !existingGroups.Contains(g)).ToList();

        var now = DateTime.UtcNow;
        foreach (var gc in groupsToInsert)
        {
            var item = new SysAccess
            {
                GroupCode = gc,
                ObjectCode = objCode,
                LogLUDTimeUTC = now,
                LogLUBy = actor,
                so_ObjectCode = obj.ObjectCode,
                so_ObjectName = obj.ObjectName,
                so_ServiceCode = obj.ServiceCode,
                so_ObjectType = obj.ObjectType,
                so_FlagExecModal = obj.FlagExecModal,
                so_FlagActive = obj.FlagActive
            };
            db.SysAccesses.Add(item);
        }
        await db.SaveChangesAsync();

        // Khi gán/bỏ gán MENU cho nhóm -> recompute FUNC union theo SysObjectFunctions cho mọi nhóm bị ảnh hưởng (thêm/gỡ)
        if (string.Equals(obj.ObjectType, "MENU", StringComparison.OrdinalIgnoreCase))
        {
            var affectedGroups = toRemove.Select(x => x.GroupCode)
                .Concat(groupsToInsert)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (affectedGroups.Count > 0)
            {
                var allObjsByCode = await db.SysObjects.AsNoTracking().ToDictionaryAsync(x => x.ObjectCode);
                var allMenuFuncs = await db.SysObjectFunctions.AsNoTracking().ToListAsync();
                foreach (var gc in affectedGroups)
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

                    var fnToRemove = currentAccesses.Where(x => !desired.Contains(x.ObjectCode)).ToList();
                    if (fnToRemove.Count > 0) db.SysAccesses.RemoveRange(fnToRemove);

                    var currentSet = currentAccesses.Select(x => x.ObjectCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    foreach (var oc in desired.Where(c => !currentSet.Contains(c)))
                    {
                        if (!allObjsByCode.TryGetValue(oc, out var fObj)) continue;
                        db.SysAccesses.Add(new SysAccess
                        {
                            GroupCode = gc,
                            ObjectCode = oc,
                            LogLUDTimeUTC = now,
                            LogLUBy = actor,
                            so_ObjectCode = fObj.ObjectCode,
                            so_ObjectName = fObj.ObjectName,
                            so_ServiceCode = fObj.ServiceCode,
                            so_ObjectType = fObj.ObjectType,
                            so_FlagExecModal = fObj.FlagExecModal,
                            so_FlagActive = fObj.FlagActive
                        });
                    }
                }
                await db.SaveChangesAsync();
            }
        }

        var resultAccesses = await db.SysAccesses.AsNoTracking().Where(x => x.ObjectCode == objCode).OrderBy(x => x.GroupCode).ToListAsync();
        return (true, $"Đã cập nhật {resultAccesses.Count} nhóm quyền cho '{objCode}'.", resultAccesses);
    }

    // ── 11. Sys_Group / GetSysUser ──────────────────────────────────────
    public async Task<SysGroupUsersVm> GetSysGroupUsersAsync(string? groupCode, string? keyword = null)
    {
        var allGroups = await db.SysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync();
        var code = string.IsNullOrWhiteSpace(groupCode)
            ? (allGroups.FirstOrDefault()?.GroupCode ?? "GRP_ADMIN")
            : NormCode(groupCode);
        var grp = allGroups.FirstOrDefault(x => x.GroupCode == code);

        var userQ = db.SysUsers.AsNoTracking().Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            userQ = userQ.Where(x => EF.Functions.Like(x.UserCode, p, "\\") || EF.Functions.Like(x.UserName, p, "\\"));
        }
        var allUsers = await userQ.AsNoTracking().OrderBy(x => x.UserCode).ToListAsync();
        var inGroup = await db.SysUserInGroups.AsNoTracking().Where(x => x.GroupCode == code).OrderBy(x => x.UserCode).ToListAsync();

        return new SysGroupUsersVm
        {
            GroupCode = code,
            Group = grp,
            AllGroups = allGroups,
            AllUsers = allUsers,
            UsersInGroup = inGroup,
            AssignedUserCodes = inGroup.Select(x => x.UserCode).ToHashSet(StringComparer.OrdinalIgnoreCase)
        };
    }

    public async Task<(bool ok, string msg, List<SysUserInGroup> data)> SaveUserInGroupAsync(
        string groupCode, List<string> userCodes, string? mst, string actor, List<string>? visibleUserCodes = null, bool scoped = false)
    {
        var code = NormCode(groupCode);
        var grp = await db.SysGroups.AsNoTracking().FirstOrDefaultAsync(x => x.GroupCode == code);
        if (grp == null) return (false, $"Không tìm thấy nhóm quyền '{groupCode}'.", []);

        if (scoped && (visibleUserCodes == null || visibleUserCodes.Count == 0))
            return (false, "Danh sách người dùng hiển thị đang trống trong chế độ lọc (scoped=true), từ chối lưu để tránh xóa nhầm thành viên nhóm.", []);

        var normalizedUsers = userCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (normalizedUsers.Count > 0)
        {
            var allUsersLower = (await db.SysUsers.AsNoTracking().Select(u => u.UserCode).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingUser = normalizedUsers.FirstOrDefault(u => !allUsersLower.Contains(u));
            if (missingUser != null)
                return (false, $"Mã người dùng '{missingUser}' không tồn tại trong hệ thống.", []);
        }

        var visibleSet = visibleUserCodes != null && visibleUserCodes.Count > 0
            ? visibleUserCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : null;

        var existing = await db.SysUserInGroups.Where(x => x.GroupCode == code).ToListAsync();
        var toRemove = visibleSet == null
            ? existing
            : existing.Where(x => visibleSet.Contains(x.UserCode)).ToList();
        db.SysUserInGroups.RemoveRange(toRemove);

        var preservedSet = existing
            .Where(x => visibleSet != null && !visibleSet.Contains(x.UserCode))
            .Select(x => x.UserCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = DateTime.UtcNow;
        var effectiveMst = string.IsNullOrWhiteSpace(mst) ? grp.MST : mst.Trim();
        foreach (var uc in normalizedUsers)
        {
            if (preservedSet.Contains(uc)) continue;
            var row = new SysUserInGroup
            {
                GroupCode = code,
                UserCode = uc,
                MST = effectiveMst,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.SysUserInGroups.Add(row);
        }
        await db.SaveChangesAsync();
        var finalRows = await db.SysUserInGroups.AsNoTracking().Where(x => x.GroupCode == code).OrderBy(x => x.UserCode).ToListAsync();
        return (true, $"Đã gán {finalRows.Count} người dùng vào nhóm '{code}'.", finalRows);
    }

    // ── 12. Map_UserInNotifyType / BindDataMap_UserInNotifyType ─────────
    public async Task<NotifyMatrixVm> GetNotifyMatrixAsync(string? keyword, string? mst)
    {
        var uq = db.ManageNotifies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            var userCodesInMst = await db.SysUsers.AsNoTracking()
                .Where(u => u.MST != null && u.MST == m)
                .Select(u => u.UserCode)
                .ToListAsync();
            uq = uq.Where(x => userCodesInMst.Contains(x.UserCode));
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var p = $"%{EscapeLike(keyword.Trim())}%";
            uq = uq.Where(x => EF.Functions.Like(x.UserCode, p, "\\") || EF.Functions.Like(x.UserName, p, "\\"));
        }
        var users = await uq.AsNoTracking().OrderBy(x => x.UserCode).ToListAsync();
        var types = await db.NotifyTypeMasters.AsNoTracking().OrderBy(x => x.NotifyType).ToListAsync();
        var mappings = await db.UserInNotifyTypes.AsNoTracking().ToListAsync();

        return new NotifyMatrixVm
        {
            Keyword = keyword ?? "",
            Mst = mst ?? "",
            Users = users,
            NotifyTypes = types,
            Mappings = mappings
        };
    }

    public async Task<(bool ok, string msg, int count)> SaveNotifyMatrixAsync(List<NotifyMapCellInput> cells, string actor)
    {
        var validCells = (cells ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.UserCode) && !string.IsNullOrWhiteSpace(c.NotifyType))
            .ToList();
        if (validCells.Count == 0)
            return (false, "ErrVinaContract.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid: Danh sách phân quyền nhận thông báo không được trống.", 0);

        var now = DateTime.UtcNow;
        int updated = 0;
        foreach (var cell in validCells)
        {
            var uc = cell.UserCode.Trim();
            var nt = NormCode(cell.NotifyType);
            var flag = cell.FlagNotify == "1" || cell.FlagNotify.Equals("true", StringComparison.OrdinalIgnoreCase) ? "1" : "0";

            var existing = await db.UserInNotifyTypes.FirstOrDefaultAsync(x => x.UserCode == uc && x.NotifyType == nt);
            if (existing == null)
            {
                db.UserInNotifyTypes.Add(new UserInNotifyType
                {
                    UserCode = uc,
                    NotifyType = nt,
                    FlagNotify = flag,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                });
            }
            else
            {
                existing.FlagNotify = flag;
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
            }
            updated++;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã lưu {updated} cấu hình phân quyền nhận thông báo.", updated);
    }

    public async Task<(bool ok, string msg, NotifyTypeMaster? data)> UpsertNotifyTypeAsync(NotifyTypeInput input)
    {
        var code = NormCode(input.NotifyType);
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.NotifyDesc))
            return (false, "Mã loại thông báo và Mô tả là bắt buộc.", null);
        var row = await db.NotifyTypeMasters.FirstOrDefaultAsync(x => x.NotifyType == code);
        if (row == null)
        {
            row = new NotifyTypeMaster
            {
                NotifyType = code,
                NotifyDesc = input.NotifyDesc.Trim(),
                DefaultActive = input.DefaultActive,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = input.Actor ?? "system"
            };
            db.NotifyTypeMasters.Add(row);
        }
        else
        {
            row.NotifyDesc = input.NotifyDesc.Trim();
            row.DefaultActive = input.DefaultActive;
            row.LogLUDTimeUTC = DateTime.UtcNow;
            row.LogLUBy = input.Actor ?? "system";
        }
        await db.SaveChangesAsync();
        return (true, $"Đã lưu loại thông báo '{code}'.", row);
    }
}
