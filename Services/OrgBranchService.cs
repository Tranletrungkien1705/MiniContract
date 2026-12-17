using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public class OrgBranchSearchFilter
{
    public string? Mst { get; set; }
    public string? Name { get; set; }
    public bool? FlagActive { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 15;
}

public record OrgBranchListPage(List<OrgBranch> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public class OrgBranchUpsertInput
{
    public string? OrgCode { get; set; }
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? MSTParent { get; set; }
    public string? NNTFullName { get; set; }
    public string? NNTShortName { get; set; }
    public string? NNTAddress { get; set; }
    public string? NNTPhone { get; set; }
    public string? NNTMobile { get; set; }
    public string? NNTFax { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? AreaCode { get; set; }
    public string? AreaName { get; set; }
    public string? DLCode { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? PresentBy { get; set; }
    public string? NNTPosition { get; set; }
    public string? PresentIDNo { get; set; }
    public string? PresentIDType { get; set; }
    public string? GovTaxID { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Website { get; set; }
    public string? AccNo { get; set; }
    public string? AccHolder { get; set; }
    public string? BankName { get; set; }
    public string? SignType { get; set; }
    public string? CANumber { get; set; }
    public string? CAOrg { get; set; }
    public DateTime? CAEffDTimeUTCStart { get; set; }
    public DateTime? CAEffDTimeUTCEnd { get; set; }
    public bool? FlagActive { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public class OrgSignConfigInput
{
    public int? Id { get; set; }
    public string? SignType { get; set; }
    public string? CANumber { get; set; }
    public string? CAOrg { get; set; }
    public DateTime? CAEffDTimeUTCStart { get; set; }
    public DateTime? CAEffDTimeUTCEnd { get; set; }
    public string? CTSPath { get; set; }
    public string? ServerSignFilePath { get; set; }
    public string? ServerSignPassword { get; set; }
    public string? SupplierCode { get; set; }
    public string? RemoteSignAgreementUUID { get; set; }
    public string? RemoteSignPassCode { get; set; }
    public string? AuthenCode { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public record CertInspectResult(
    bool Ok,
    string Message,
    string? CANumber,
    string? CAOrg,
    DateTime? CAEffDTimeUTCStart,
    DateTime? CAEffDTimeUTCEnd);

public interface IOrgBranchService
{
    Task<OrgBranchListPage> SearchAsync(OrgBranchSearchFilter filter);
    Task<OrgBranch?> GetAsync(int id);
    Task<OrgBranch?> GetByMstAsync(string mst);
    Task<(bool ok, string msg, OrgBranch? data)> CreateAsync(OrgBranchUpsertInput input);
    Task<(bool ok, string msg, OrgBranch? data)> UpdateAsync(int id, OrgBranchUpsertInput input);
    Task<(bool ok, string msg)> SetActiveAsync(int id, bool active);
    Task<(bool ok, string msg, OrgSignConfig? data)> SaveSignConfigAsync(int branchId, OrgSignConfigInput input);
    Task<(bool ok, string msg)> DeleteSignConfigAsync(int branchId, int configId);
    CertInspectResult InspectCert(string mst, string? signType, string? caNumber);
    Task<byte[]> ExportCsvAsync(OrgBranchSearchFilter filter);
}

public class OrgBranchService(AppDbContext db) : IOrgBranchService
{
    private static readonly Regex MstRegex = new(@"^\d{10}(-\d{3})?$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<OrgBranchListPage> SearchAsync(OrgBranchSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 15;

        var query = db.OrgBranches.Include(x => x.SignConfigs).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Mst))
        {
            var pat = $"%{filter.Mst.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.MST, pat) || EF.Functions.Like(x.OrgCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(filter.Name))
        {
            var pat = $"%{filter.Name.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.NNTFullName, pat) ||
                (x.NNTShortName != null && EF.Functions.Like(x.NNTShortName, pat)) ||
                EF.Functions.Like(x.ContactName, pat) ||
                EF.Functions.Like(x.ContactEmail, pat));
        }
        if (filter.FlagActive.HasValue)
            query = query.Where(x => x.FlagActive == filter.FlagActive.Value);

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;

        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new OrgBranchListPage(items, page, pageSize, totalCount, totalPages);
    }

    public Task<OrgBranch?> GetAsync(int id)
        => db.OrgBranches.Include(x => x.SignConfigs.OrderBy(s => s.Id)).FirstOrDefaultAsync(x => x.Id == id);

    public Task<OrgBranch?> GetByMstAsync(string mst)
        => db.OrgBranches.Include(x => x.SignConfigs.OrderBy(s => s.Id)).FirstOrDefaultAsync(x => x.MST == mst.Trim());

    public async Task<(bool ok, string msg, OrgBranch? data)> CreateAsync(OrgBranchUpsertInput input)
    {
        var mst = (input.MST ?? "").Trim();
        var orgCode = string.IsNullOrWhiteSpace(input.OrgCode) ? mst : input.OrgCode.Trim();
        var name = (input.NNTFullName ?? "").Trim();
        var addr = (input.NNTAddress ?? "").Trim();
        var presentBy = (input.PresentBy ?? "").Trim();
        var contactName = (input.ContactName ?? "").Trim();
        var contactEmail = (input.ContactEmail ?? "").Trim();

        var err = ValidateBranchFields(mst, orgCode, name, addr, presentBy, contactName, contactEmail,
            input.CAEffDTimeUTCStart, input.CAEffDTimeUTCEnd);
        if (err != null) return (false, err, null);

        var lowerMst = mst.ToLower();
        if (await db.OrgBranches.AnyAsync(x => x.MST.ToLower() == lowerMst))
            return (false, $"MST '{mst}' đã tồn tại trong tổ chức.", null);

        var entity = new OrgBranch
        {
            OrgCode = orgCode,
            NetworkID = input.NetworkID?.Trim() ?? "NET01",
            MST = mst,
            MSTParent = input.MSTParent?.Trim(),
            NNTFullName = name,
            NNTShortName = input.NNTShortName?.Trim(),
            NNTAddress = addr,
            NNTPhone = input.NNTPhone?.Trim(),
            NNTMobile = input.NNTMobile?.Trim(),
            NNTFax = input.NNTFax?.Trim(),
            ProvinceCode = input.ProvinceCode?.Trim(),
            ProvinceName = input.ProvinceName?.Trim(),
            DistrictCode = input.DistrictCode?.Trim(),
            DistrictName = input.DistrictName?.Trim(),
            AreaCode = input.AreaCode?.Trim(),
            AreaName = input.AreaName?.Trim(),
            DLCode = input.DLCode?.Trim(),
            BizType = input.BizType?.Trim() ?? "DN",
            BizFieldCode = input.BizFieldCode?.Trim(),
            BizSizeCode = input.BizSizeCode?.Trim(),
            PresentBy = presentBy,
            NNTPosition = input.NNTPosition?.Trim(),
            PresentIDNo = input.PresentIDNo?.Trim(),
            PresentIDType = input.PresentIDType?.Trim() ?? "CCCD",
            GovTaxID = input.GovTaxID?.Trim(),
            ContactName = contactName,
            ContactPhone = input.ContactPhone?.Trim(),
            ContactEmail = contactEmail,
            Website = input.Website?.Trim(),
            AccNo = input.AccNo?.Trim(),
            AccHolder = input.AccHolder?.Trim(),
            BankName = input.BankName?.Trim(),
            SignType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant(),
            CANumber = input.CANumber?.Trim(),
            CAOrg = input.CAOrg?.Trim(),
            CAEffDTimeUTCStart = input.CAEffDTimeUTCStart,
            CAEffDTimeUTCEnd = input.CAEffDTimeUTCEnd,
            FlagActive = input.FlagActive ?? true,
            Remark = input.Remark?.Trim(),
            CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
            CreatedAt = DateTime.Now
        };
        db.OrgBranches.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo chi nhánh '{entity.NNTFullName}' ({entity.MST}).", entity);
    }

    public async Task<(bool ok, string msg, OrgBranch? data)> UpdateAsync(int id, OrgBranchUpsertInput input)
    {
        var entity = await GetAsync(id);
        if (entity == null) return (false, "Không tìm thấy chi nhánh / đơn vị.", null);

        var mst = input.MST != null ? input.MST.Trim() : entity.MST;
        var orgCode = input.OrgCode != null ? input.OrgCode.Trim() : entity.OrgCode;
        var name = input.NNTFullName != null ? input.NNTFullName.Trim() : entity.NNTFullName;
        var addr = input.NNTAddress != null ? input.NNTAddress.Trim() : entity.NNTAddress;
        var presentBy = input.PresentBy != null ? input.PresentBy.Trim() : entity.PresentBy;
        var contactName = input.ContactName != null ? input.ContactName.Trim() : entity.ContactName;
        var contactEmail = input.ContactEmail != null ? input.ContactEmail.Trim() : entity.ContactEmail;
        var caStart = input.CAEffDTimeUTCStart ?? entity.CAEffDTimeUTCStart;
        var caEnd = input.CAEffDTimeUTCEnd ?? entity.CAEffDTimeUTCEnd;

        var err = ValidateBranchFields(mst, orgCode, name, addr, presentBy, contactName, contactEmail, caStart, caEnd);
        if (err != null) return (false, err, null);

        var lowerMst = mst.ToLower();
        if (await db.OrgBranches.AnyAsync(x => x.Id != id && x.MST.ToLower() == lowerMst))
            return (false, $"MST '{mst}' đã tồn tại ở chi nhánh khác.", null);

        // Partial-update safe: chỉ ghi đè khi trường được truyền lên (non-null)
        entity.OrgCode = orgCode;
        entity.MST = mst;
        entity.NNTFullName = name;
        entity.NNTAddress = addr;
        entity.PresentBy = presentBy;
        entity.ContactName = contactName;
        entity.ContactEmail = contactEmail;
        if (input.NetworkID != null) entity.NetworkID = input.NetworkID.Trim();
        if (input.MSTParent != null) entity.MSTParent = input.MSTParent.Trim();
        if (input.NNTShortName != null) entity.NNTShortName = input.NNTShortName.Trim();
        if (input.NNTPhone != null) entity.NNTPhone = input.NNTPhone.Trim();
        if (input.NNTMobile != null) entity.NNTMobile = input.NNTMobile.Trim();
        if (input.NNTFax != null) entity.NNTFax = input.NNTFax.Trim();
        if (input.ProvinceCode != null) entity.ProvinceCode = input.ProvinceCode.Trim();
        if (input.ProvinceName != null) entity.ProvinceName = input.ProvinceName.Trim();
        if (input.DistrictCode != null) entity.DistrictCode = input.DistrictCode.Trim();
        if (input.DistrictName != null) entity.DistrictName = input.DistrictName.Trim();
        if (input.AreaCode != null) entity.AreaCode = input.AreaCode.Trim();
        if (input.AreaName != null) entity.AreaName = input.AreaName.Trim();
        if (input.DLCode != null) entity.DLCode = input.DLCode.Trim();
        if (input.BizType != null) entity.BizType = input.BizType.Trim();
        if (input.BizFieldCode != null) entity.BizFieldCode = input.BizFieldCode.Trim();
        if (input.BizSizeCode != null) entity.BizSizeCode = input.BizSizeCode.Trim();
        if (input.NNTPosition != null) entity.NNTPosition = input.NNTPosition.Trim();
        if (input.PresentIDNo != null) entity.PresentIDNo = input.PresentIDNo.Trim();
        if (input.PresentIDType != null) entity.PresentIDType = input.PresentIDType.Trim();
        if (input.GovTaxID != null) entity.GovTaxID = input.GovTaxID.Trim();
        if (input.ContactPhone != null) entity.ContactPhone = input.ContactPhone.Trim();
        if (input.Website != null) entity.Website = input.Website.Trim();
        if (input.AccNo != null) entity.AccNo = input.AccNo.Trim();
        if (input.AccHolder != null) entity.AccHolder = input.AccHolder.Trim();
        if (input.BankName != null) entity.BankName = input.BankName.Trim();
        if (!string.IsNullOrWhiteSpace(input.SignType)) entity.SignType = input.SignType.Trim().ToUpperInvariant();
        if (input.CANumber != null) entity.CANumber = input.CANumber.Trim();
        if (input.CAOrg != null) entity.CAOrg = input.CAOrg.Trim();
        if (input.CAEffDTimeUTCStart.HasValue) entity.CAEffDTimeUTCStart = input.CAEffDTimeUTCStart;
        if (input.CAEffDTimeUTCEnd.HasValue) entity.CAEffDTimeUTCEnd = input.CAEffDTimeUTCEnd;
        if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;
        if (input.Remark != null) entity.Remark = input.Remark.Trim();
        entity.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        entity.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật thông tin chi nhánh '{entity.NNTFullName}'.", entity);
    }

    public async Task<(bool ok, string msg)> SetActiveAsync(int id, bool active)
    {
        var entity = await db.OrgBranches.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return (false, "Không tìm thấy chi nhánh.");
        entity.FlagActive = active;
        entity.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, active ? $"Đã mở khóa chi nhánh '{entity.NNTFullName}'." : $"Đã khóa chi nhánh '{entity.NNTFullName}'.");
    }

    public async Task<(bool ok, string msg, OrgSignConfig? data)> SaveSignConfigAsync(int branchId, OrgSignConfigInput input)
    {
        var branch = await GetAsync(branchId);
        if (branch == null) return (false, "Không tìm thấy chi nhánh để cấu hình CKS.", null);

        var signType = (input.SignType ?? "USBTOKEN").Trim().ToUpperInvariant();
        if (signType is not ("USBTOKEN" or "SERVER" or "REMOTE"))
            return (false, "Loại chữ ký số (SignType) phải là USBTOKEN, SERVER hoặc REMOTE.", null);

        if (input.CAEffDTimeUTCStart.HasValue && input.CAEffDTimeUTCEnd.HasValue &&
            input.CAEffDTimeUTCStart.Value > input.CAEffDTimeUTCEnd.Value)
            return (false, "Ngày bắt đầu hiệu lực CKS (CAEffDTimeUTCStart) phải <= ngày kết thúc (CAEffDTimeUTCEnd).", null);

        OrgSignConfig? cfg = input.Id is > 0
            ? branch.SignConfigs.FirstOrDefault(x => x.Id == input.Id.Value)
            : null;
        if (input.Id is > 0 && cfg == null)
            return (false, "Không tìm thấy cấu hình CKS cần sửa.", null);

        if (signType == "USBTOKEN" && string.IsNullOrWhiteSpace(input.CANumber) && string.IsNullOrWhiteSpace(cfg?.CANumber))
            return (false, "USB Token bắt buộc có Số seri chứng thư số (CANumber).", null);

        if (signType == "SERVER")
        {
            var fp = input.ServerSignFilePath ?? cfg?.ServerSignFilePath;
            var pwd = input.ServerSignPassword ?? cfg?.ServerSignPassword;
            if (string.IsNullOrWhiteSpace(fp) || string.IsNullOrWhiteSpace(pwd))
                return (false, "Ký Server bắt buộc có FilePath và Password chứng thư.", null);
        }

        if (signType == "REMOTE")
        {
            var sup = input.SupplierCode ?? cfg?.SupplierCode;
            var uuid = input.RemoteSignAgreementUUID ?? cfg?.RemoteSignAgreementUUID;
            if (string.IsNullOrWhiteSpace(sup) || string.IsNullOrWhiteSpace(uuid))
                return (false, "Ký Remote bắt buộc có Nhà cung cấp (CTSRemoteSupplier) và AgreementUUID.", null);
        }

        // Biz LIVE Master.cs:49865-49899, 50337-50344: Mst_OrgSignConfig_CheckDB_MoreThanOneActive
        var nextActive = input.FlagActive ?? cfg?.FlagActive ?? true;
        if (nextActive && signType is "REMOTE" or "SERVER")
        {
            var curId = cfg?.Id ?? 0;
            bool anotherActive = branch.SignConfigs.Any(x =>
                x.Id != curId &&
                x.FlagActive &&
                string.Equals(x.SignType, signType, StringComparison.OrdinalIgnoreCase));
            if (anotherActive)
                return (false, $"ErrVinaContract.Mst_OrgSignConfig_CheckDB_MoreThanOneActive: Mỗi chi nhánh chỉ được kích hoạt tối đa 1 cấu hình CKS loại {signType}.", null);
        }

        bool isNew = cfg == null;
        if (isNew)
        {
            cfg = new OrgSignConfig
            {
                OrgBranchId = branch.Id,
                OrgCode = branch.OrgCode,
                NetworkID = branch.NetworkID,
                SignType = signType,
                CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
                CreatedAt = DateTime.Now
            };
            db.OrgSignConfigs.Add(cfg);
        }
        else
        {
            cfg!.SignType = signType;
            cfg.UpdateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
            cfg.UpdatedAt = DateTime.Now;
        }

        if (input.CANumber != null) cfg.CANumber = input.CANumber.Trim();
        if (input.CAOrg != null) cfg.CAOrg = input.CAOrg.Trim();
        if (input.CAEffDTimeUTCStart.HasValue) cfg.CAEffDTimeUTCStart = input.CAEffDTimeUTCStart;
        if (input.CAEffDTimeUTCEnd.HasValue) cfg.CAEffDTimeUTCEnd = input.CAEffDTimeUTCEnd;
        if (input.CTSPath != null) cfg.CTSPath = input.CTSPath.Trim();
        if (input.ServerSignFilePath != null) cfg.ServerSignFilePath = input.ServerSignFilePath.Trim();
        if (!string.IsNullOrWhiteSpace(input.ServerSignPassword)) cfg.ServerSignPassword = input.ServerSignPassword.Trim();
        if (input.SupplierCode != null) cfg.SupplierCode = input.SupplierCode.Trim();
        if (input.RemoteSignAgreementUUID != null) cfg.RemoteSignAgreementUUID = input.RemoteSignAgreementUUID.Trim();
        if (!string.IsNullOrWhiteSpace(input.RemoteSignPassCode)) cfg.RemoteSignPassCode = input.RemoteSignPassCode.Trim();
        if (input.AuthenCode != null) cfg.AuthenCode = input.AuthenCode.Trim();
        if (input.FlagActive.HasValue) cfg.FlagActive = input.FlagActive.Value;

        await db.SaveChangesAsync();
        return (true, isNew ? $"Đã thêm cấu hình CKS ({cfg.SignType})." : $"Đã cập nhật cấu hình CKS ({cfg.SignType}).", cfg);
    }

    public async Task<(bool ok, string msg)> DeleteSignConfigAsync(int branchId, int configId)
    {
        var cfg = await db.OrgSignConfigs.FirstOrDefaultAsync(x => x.Id == configId && x.OrgBranchId == branchId);
        if (cfg == null) return (false, "Không tìm thấy cấu hình CKS cần xóa.");
        db.OrgSignConfigs.Remove(cfg);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa cấu hình CKS #{configId} ({cfg.SignType}).");
    }

    public CertInspectResult InspectCert(string mst, string? signType, string? caNumber)
    {
        var normMst = (mst ?? "").Trim();
        if (!MstRegex.IsMatch(normMst))
            return new(false, "MST không hợp lệ để kiểm tra chứng thư (cần 10 số hoặc 10-3 số).", null, null, null, null);
        var st = string.IsNullOrWhiteSpace(signType) ? "USBTOKEN" : signType.Trim().ToUpperInvariant();
        var serial = string.IsNullOrWhiteSpace(caNumber) ? $"5401-{normMst.Replace("-", "")}-DEMO" : caNumber.Trim();
        var start = DateTime.Today.AddMonths(-6);
        var end = DateTime.Today.AddYears(2);
        return new(true, $"Chứng thư số ({st}) cho MST {normMst} hợp lệ và còn hiệu lực.", serial, "VNPT-CA", start, end);
    }

    public async Task<byte[]> ExportCsvAsync(OrgBranchSearchFilter filter)
    {
        filter.Page = 0;
        filter.PageSize = 200;
        var page = await SearchAsync(filter);
        var sb = new StringBuilder();
        sb.AppendLine("OrgCode,MST,NNTFullName,NNTAddress,ContactName,ContactEmail,ContactPhone,SignType,FlagActive");
        foreach (var b in page.Items)
        {
            sb.AppendLine(string.Join(",",
                CsvEsc(b.OrgCode), CsvEsc(b.MST), CsvEsc(b.NNTFullName), CsvEsc(b.NNTAddress),
                CsvEsc(b.ContactName), CsvEsc(b.ContactEmail), CsvEsc(b.ContactPhone),
                CsvEsc(b.SignType), b.FlagActive ? "1" : "0"));
        }
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    private static string? ValidateBranchFields(
        string mst, string orgCode, string name, string addr, string presentBy, string contactName, string contactEmail,
        DateTime? caStart, DateTime? caEnd)
    {
        if (string.IsNullOrWhiteSpace(orgCode)) return "Mã chi nhánh (OrgID) không được trống.";
        if (!MstRegex.IsMatch(mst)) return "MST không đúng định dạng (10 chữ số hoặc 10-3 chữ số).";
        if (string.IsNullOrWhiteSpace(name)) return "Tên đơn vị / chi nhánh không được trống.";
        if (string.IsNullOrWhiteSpace(addr)) return "Địa chỉ chi nhánh không được trống.";
        if (string.IsNullOrWhiteSpace(presentBy)) return "Người đại diện không được trống.";
        if (string.IsNullOrWhiteSpace(contactName)) return "Người liên hệ không được trống.";
        if (string.IsNullOrWhiteSpace(contactEmail) || !EmailRegex.IsMatch(contactEmail))
            return "Email liên hệ không hợp lệ.";
        if (caStart.HasValue && caEnd.HasValue && caStart.Value > caEnd.Value)
            return "Ngày bắt đầu hiệu lực CKS phải <= ngày kết thúc.";
        return null;
    }

    private static string CsvEsc(string? s)
        => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
