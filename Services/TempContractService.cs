using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public class TempContractSearchFilter
{
    public string? ContractName { get; set; }
    public string? ContractType { get; set; }
    public string? OrgCode { get; set; }
    public bool? FlagActive { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 15;
}

public record TempContractListPage(
    List<TempContract> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public class TempContractPartyInput
{
    public string PartyCode { get; set; } = "PARTY_A";
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? MST { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerWebsite { get; set; }
    public string? BankAccountNo { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public string? Description { get; set; }
    public bool FlagActive { get; set; } = true;
}

public class TempContractUserInput
{
    public string PartyCode { get; set; } = "PARTY_A";
    public int Idx { get; set; } = 1;
    public string? UserCodeSysSign { get; set; }
    public string? UserCodeSign { get; set; }
    public string UserNameSign { get; set; } = "";
    public string? UserEmail { get; set; }
    public string? UserPhone { get; set; }
    public string? UserZalo { get; set; }
    public string? AccessKey { get; set; }
    public string? SignDetailJson { get; set; }
    public bool FlagActive { get; set; } = true;
}

public class TempContractElementInput
{
    public string? ElementId { get; set; }
    public string? SignByCode { get; set; }
    public string? DataType { get; set; }
    public string ElementType { get; set; } = "DIGITAL";
    public string? ParamContractCode { get; set; }
    public string? ElementCode { get; set; }
    public string? ElementName { get; set; }
    public string? ElementDes { get; set; }
    public string? ElementTypeValue { get; set; }
    public int PageIdx { get; set; } = 1;
    public decimal ElementX { get; set; }
    public decimal ElementY { get; set; }
    public decimal ElementWidth { get; set; } = 180;
    public decimal ElementHeight { get; set; } = 60;
    public decimal PageWidth { get; set; } = 595;
    public decimal PageHeight { get; set; } = 842;
    public string? ElementImageName { get; set; }
    public string? FlagIsFilePath { get; set; }
    public string? SignTypeCTS { get; set; }
    public bool FlagActive { get; set; } = true;
}

public class TempContractFileInput
{
    public int Idx { get; set; }
    public string ContractFileName { get; set; } = "";
    public string? ContractFilePath { get; set; }
    public string? ContractFileDesc { get; set; }
    public string? RefDocType { get; set; }
    public bool FlagPublic { get; set; } = true;
    public bool FlagActive { get; set; } = true;
}

public class TempContractUpsertInput
{
    public string? TContractCode { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgCode { get; set; }
    public string? ContractType { get; set; }
    public int? TypeId { get; set; }
    public string? TContracName { get; set; }
    public string? ContractName { get; set; }
    public string? TContractBody { get; set; }
    public string? TContractFileName { get; set; }
    public string? TContractFilePath { get; set; }
    public string? TContractFileVersion { get; set; }
    public bool? FlagIsFilePath { get; set; }
    public bool? FlagCreatePartnerSignFirst { get; set; }
    public bool? FlagCheckOrderSign { get; set; }
    public bool? FlagSysGenAccessKey { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
    public List<TempContractPartyInput>? Parties { get; set; }
    public List<TempContractUserInput>? Users { get; set; }
    public List<TempContractElementInput>? Elements { get; set; }
    public List<TempContractFileInput>? Files { get; set; }
}

public interface ITempContractService
{
    Task<TempContractListPage> SearchAsync(TempContractSearchFilter filter);
    Task<TempContract?> GetAsync(int id);
    Task<TempContract?> GetByCodeAsync(string tContractCode);
    Task<(bool ok, string msg, TempContract? data)> SaveAsync(int? id, TempContractUpsertInput input, string act = "save");
    Task<(bool ok, string msg, TempContract? data)> CopyAsync(int id, string? actor = null);
    Task<(bool ok, string msg, int count)> SetActiveAsync(List<int> ids, bool active);
    Task<(bool ok, string msg, int count)> DeleteAsync(List<int> ids);
    Task<(bool ok, string msg, Contract? contract)> UseForContractAsync(int tempContractId, string? actor = null);
    Task<byte[]> ExportCsvAsync(TempContractSearchFilter filter);
}

public class TempContractService(AppDbContext db) : ITempContractService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly HashSet<string> ValidElementTypes = new(StringComparer.OrdinalIgnoreCase)
        { "DIGITAL", "ELECTRONIC", "SHORT", "CONTRACTNO", "CONTRACTDATE", "TEXT", "DATE", "NUMBER" };

    public async Task<TempContractListPage> SearchAsync(TempContractSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 15;

        var query = db.TempContracts
            .Include(x => x.Parties)
            .Include(x => x.Users)
            .Include(x => x.Elements)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.ContractName))
        {
            var pat = $"%{filter.ContractName.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.TContracName, pat) ||
                EF.Functions.Like(x.TContractCode, pat) ||
                (x.ContractName != null && EF.Functions.Like(x.ContractName, pat)));
        }
        if (!string.IsNullOrWhiteSpace(filter.ContractType))
        {
            var ct = filter.ContractType.Trim();
            query = query.Where(x => x.ContractType == ct);
        }
        if (!string.IsNullOrWhiteSpace(filter.OrgCode))
        {
            var oc = filter.OrgCode.Trim();
            query = query.Where(x => x.OrgCode == oc);
        }
        if (filter.FlagActive.HasValue)
            query = query.Where(x => x.FlagActive == filter.FlagActive.Value);
        if (filter.FromDate.HasValue)
        {
            var fd = filter.FromDate.Value.Date;
            query = query.Where(x => x.CreatedAt >= fd);
        }
        if (filter.ToDate.HasValue)
        {
            var td = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(x => x.CreatedAt < td);
        }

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

        return new TempContractListPage(items, page, pageSize, totalCount, totalPages);
    }

    public Task<TempContract?> GetAsync(int id)
        => db.TempContracts
            .Include(x => x.Parties.OrderBy(p => p.Id))
            .Include(x => x.Users.OrderBy(u => u.Idx).ThenBy(u => u.Id))
            .Include(x => x.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id))
            .Include(x => x.Files.OrderBy(f => f.Idx).ThenBy(f => f.Id))
            .FirstOrDefaultAsync(x => x.Id == id);

    public Task<TempContract?> GetByCodeAsync(string tContractCode)
    {
        var norm = (tContractCode ?? "").Trim().ToLower();
        return db.TempContracts
            .Include(x => x.Parties.OrderBy(p => p.Id))
            .Include(x => x.Users.OrderBy(u => u.Idx).ThenBy(u => u.Id))
            .Include(x => x.Elements.OrderBy(e => e.PageIdx).ThenBy(e => e.Id))
            .Include(x => x.Files.OrderBy(f => f.Idx).ThenBy(f => f.Id))
            .FirstOrDefaultAsync(x => x.TContractCode.ToLower() == norm);
    }

    public async Task<(bool ok, string msg, TempContract? data)> SaveAsync(int? id, TempContractUpsertInput input, string act = "save")
    {
        var name = (input.TContracName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Tên mẫu hợp đồng (TContracName) không được trống.", null);

        var remark = input.Remark?.Trim();
        if (remark is { Length: > 400 })
            return (false, "Ghi chú mẫu hợp đồng tối đa 400 ký tự.", null);

        if (input.Users != null)
        {
            var accessKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var u in input.Users.Where(x => !string.IsNullOrWhiteSpace(x.UserNameSign) || !string.IsNullOrWhiteSpace(x.UserEmail)))
            {
                if (!string.IsNullOrWhiteSpace(u.UserEmail) && !EmailRegex.IsMatch(u.UserEmail.Trim()))
                    return (false, $"Email người ký '{u.UserEmail}' không hợp lệ.", null);
                if (!string.IsNullOrWhiteSpace(u.AccessKey))
                {
                    var ak = u.AccessKey.Trim();
                    if (ak.Length < 6 || ak.Length > 50)
                        return (false, $"AccessKey của người ký '{u.UserNameSign}' phải từ 6 đến 50 ký tự (InvalidAccessKeyLength).", null);
                    if (!accessKeys.Add(ak))
                        return (false, $"AccessKey '{ak}' bị trùng lặp giữa các người ký trong mẫu (DuplicateAccessKey).", null);
                }
            }
        }

        if (input.Elements != null)
        {
            foreach (var el in input.Elements)
            {
                var et = (el.ElementType ?? "DIGITAL").Trim().ToUpperInvariant();
                if (!ValidElementTypes.Contains(et))
                    return (false, $"Loại ô ký '{el.ElementType}' không hợp lệ.", null);
            }
        }

        // Resolve TypeId <-> ContractType code & guard Mst_ContractType_CheckDB (tồn tại + FlagActive = true)
        int? typeId = input.TypeId;
        string? contractTypeCode = input.ContractType?.Trim();
        ContractType? resolvedType = null;
        if (typeId.HasValue)
        {
            resolvedType = await db.ContractTypes.FirstOrDefaultAsync(x => x.Id == typeId.Value);
            if (resolvedType != null && string.IsNullOrWhiteSpace(contractTypeCode))
                contractTypeCode = resolvedType.Code;
        }
        else if (!string.IsNullOrWhiteSpace(contractTypeCode))
        {
            var normCt = contractTypeCode.ToLower();
            resolvedType = await db.ContractTypes.FirstOrDefaultAsync(x => x.Code != null && x.Code.ToLower() == normCt);
            if (resolvedType != null) typeId = resolvedType.Id;
        }

        if (string.IsNullOrWhiteSpace(contractTypeCode) && !typeId.HasValue)
            return (false, "Vui lòng chọn Loại hợp đồng (ContractType).", null);
        if (resolvedType == null || !resolvedType.FlagActive)
            return (false, $"Loại hợp đồng '{contractTypeCode ?? typeId?.ToString()}' không tồn tại hoặc đã ngừng hoạt động (Mst_ContractType_CheckDB).", null);

        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();

        TempContract entity;
        List<TempContractParty> prevParties = [];
        List<TempContractUser> prevUsers = [];
        List<TempContractElement> prevElements = [];
        List<TempContractFile> prevFiles = [];
        if (id.HasValue && id.Value > 0)
        {
            var existing = await GetAsync(id.Value);
            if (existing == null) return (false, "Không tìm thấy mẫu hợp đồng.", null);
            entity = existing;
            prevParties = existing.Parties.ToList();
            prevUsers = existing.Users.ToList();
            prevElements = existing.Elements.ToList();
            prevFiles = existing.Files.ToList();

            var effectiveOrgCode = input.OrgCode != null ? input.OrgCode.Trim() : (existing.OrgCode ?? "");
            var lowerName = name.ToLower();
            var dupName = await db.TempContracts.AnyAsync(x =>
                x.Id != id.Value &&
                (x.OrgCode ?? "").ToLower() == effectiveOrgCode.ToLower() &&
                x.TContracName.ToLower() == lowerName);
            if (dupName)
                return (false, $"Tên mẫu hợp đồng '{name}' đã tồn tại trong đơn vị (Contract_TempContract_SaveX_TContracNameExist).", null);

            if (!string.IsNullOrWhiteSpace(input.TContractCode))
            {
                var newCode = input.TContractCode.Trim();
                var lowerNew = newCode.ToLower();
                if (await db.TempContracts.AnyAsync(x => x.Id != id.Value && x.TContractCode.ToLower() == lowerNew))
                    return (false, $"Mã mẫu hợp đồng '{newCode}' đã tồn tại.", null);
                entity.TContractCode = newCode;
            }

            if (input.NetworkID != null) entity.NetworkID = input.NetworkID.Trim();
            if (input.OrgCode != null) entity.OrgCode = input.OrgCode.Trim();
            if (contractTypeCode != null) entity.ContractType = contractTypeCode;
            if (typeId.HasValue) entity.TypeId = typeId;
            entity.TContracName = name;
            if (input.ContractName != null) entity.ContractName = input.ContractName.Trim();
            if (input.TContractBody != null) entity.TContractBody = input.TContractBody;
            if (input.TContractFileName != null) entity.TContractFileName = input.TContractFileName.Trim();
            if (input.TContractFilePath != null) entity.TContractFilePath = input.TContractFilePath.Trim();
            if (input.TContractFileVersion != null) entity.TContractFileVersion = input.TContractFileVersion.Trim();
            if (input.FlagIsFilePath.HasValue) entity.FlagIsFilePath = input.FlagIsFilePath.Value;
            if (input.FlagCreatePartnerSignFirst.HasValue) entity.FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst.Value;
            if (input.FlagCheckOrderSign.HasValue) entity.FlagCheckOrderSign = input.FlagCheckOrderSign.Value;
            if (input.FlagSysGenAccessKey.HasValue) entity.FlagSysGenAccessKey = input.FlagSysGenAccessKey.Value;
            if (input.Remark != null) entity.Remark = remark;
            if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;
            entity.LUBy = actor;
            entity.UpdatedAt = DateTime.Now;
        }
        else
        {
            var resolvedOrgCode = string.IsNullOrWhiteSpace(input.OrgCode)
                ? await db.OrgBranches.Select(b => b.OrgCode).FirstOrDefaultAsync()
                : input.OrgCode.Trim();
            var lowerName = name.ToLower();
            var dupName = await db.TempContracts.AnyAsync(x =>
                (x.OrgCode ?? "").ToLower() == (resolvedOrgCode ?? "").ToLower() &&
                x.TContracName.ToLower() == lowerName);
            if (dupName)
                return (false, $"Tên mẫu hợp đồng '{name}' đã tồn tại trong đơn vị (Contract_TempContract_SaveX_TContracNameExist).", null);

            var code = string.IsNullOrWhiteSpace(input.TContractCode)
                ? await GenerateCodeAsync()
                : input.TContractCode.Trim();
            var lowerCode = code.ToLower();
            if (await db.TempContracts.AnyAsync(x => x.TContractCode.ToLower() == lowerCode))
                return (false, $"Mã mẫu hợp đồng '{code}' đã tồn tại.", null);

            entity = new TempContract
            {
                TContractCode = code,
                NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
                OrgCode = resolvedOrgCode,
                ContractType = contractTypeCode,
                TypeId = typeId,
                TContracName = name,
                ContractName = string.IsNullOrWhiteSpace(input.ContractName) ? name : input.ContractName.Trim(),
                TContractBody = input.TContractBody,
                TContractFileName = input.TContractFileName?.Trim(),
                TContractFilePath = input.TContractFilePath?.Trim(),
                TContractFileVersion = string.IsNullOrWhiteSpace(input.TContractFileVersion) ? "1.0" : input.TContractFileVersion.Trim(),
                FlagIsFilePath = input.FlagIsFilePath ?? true,
                FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst ?? false,
                FlagCheckOrderSign = input.FlagCheckOrderSign ?? false,
                FlagSysGenAccessKey = input.FlagSysGenAccessKey ?? false,
                Remark = remark,
                FlagActive = input.FlagActive ?? true,
                CreateBy = actor,
                CreatedAt = DateTime.Now
            };
            db.TempContracts.Add(entity);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.SaveChangesAsync();

            if (input.Parties != null)
            {
                db.TempContractParties.RemoveRange(entity.Parties);
                entity.Parties.Clear();
                int pIdx = 0;
                foreach (var p in input.Parties.Where(x => !string.IsNullOrWhiteSpace(x.PartyCode) || !string.IsNullOrWhiteSpace(x.CustomerName)))
                {
                    var pCode = string.IsNullOrWhiteSpace(p.PartyCode) ? "PARTY_B" : p.PartyCode.Trim().ToUpperInvariant();
                    var prev = prevParties.FirstOrDefault(x => string.Equals(x.PartyCode, pCode, StringComparison.OrdinalIgnoreCase))
                        ?? (pIdx < prevParties.Count ? prevParties[pIdx] : null);
                    pIdx++;
                    entity.Parties.Add(new TempContractParty
                    {
                        TempContractId = entity.Id,
                        TContractCode = entity.TContractCode,
                        PartyCode = pCode,
                        CustomerCodeSys = p.CustomerCodeSys?.Trim() ?? prev?.CustomerCodeSys,
                        CustomerCode = p.CustomerCode?.Trim() ?? prev?.CustomerCode,
                        CustomerName = p.CustomerName?.Trim(),
                        MST = p.MST?.Trim(),
                        CustomerAddress = p.CustomerAddress?.Trim() ?? prev?.CustomerAddress,
                        CustomerEmail = p.CustomerEmail?.Trim(),
                        CustomerPhoneNo = p.CustomerPhoneNo?.Trim(),
                        CustomerWebsite = p.CustomerWebsite?.Trim() ?? prev?.CustomerWebsite,
                        BankAccountNo = p.BankAccountNo?.Trim() ?? prev?.BankAccountNo,
                        BankCode = p.BankCode?.Trim() ?? prev?.BankCode,
                        BankName = p.BankName?.Trim() ?? prev?.BankName,
                        RepresentName = p.RepresentName?.Trim(),
                        RepresentPosition = p.RepresentPosition?.Trim(),
                        Description = p.Description?.Trim() ?? prev?.Description,
                        FlagActive = p.FlagActive
                    });
                }
            }

            if (input.Users != null)
            {
                db.TempContractUsers.RemoveRange(entity.Users);
                entity.Users.Clear();
                int idxSeq = 1;
                int uPos = 0;
                foreach (var u in input.Users.Where(x => !string.IsNullOrWhiteSpace(x.UserNameSign) || !string.IsNullOrWhiteSpace(x.UserEmail)))
                {
                    var uParty = string.IsNullOrWhiteSpace(u.PartyCode) ? "PARTY_A" : u.PartyCode.Trim().ToUpperInvariant();
                    var prev = prevUsers.FirstOrDefault(x =>
                        string.Equals(x.PartyCode, uParty, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(x.UserNameSign, u.UserNameSign?.Trim(), StringComparison.OrdinalIgnoreCase))
                        ?? (uPos < prevUsers.Count ? prevUsers[uPos] : null);
                    uPos++;
                    entity.Users.Add(new TempContractUser
                    {
                        TempContractId = entity.Id,
                        TContractCode = entity.TContractCode,
                        PartyCode = uParty,
                        Idx = u.Idx > 0 ? u.Idx : idxSeq,
                        UserCodeSysSign = u.UserCodeSysSign?.Trim() ?? prev?.UserCodeSysSign,
                        UserCodeSign = u.UserCodeSign?.Trim() ?? prev?.UserCodeSign,
                        UserNameSign = string.IsNullOrWhiteSpace(u.UserNameSign) ? (u.UserEmail ?? "Người ký") : u.UserNameSign.Trim(),
                        UserEmail = u.UserEmail?.Trim(),
                        UserPhone = u.UserPhone?.Trim(),
                        UserZalo = u.UserZalo?.Trim(),
                        AccessKey = u.AccessKey != null ? u.AccessKey.Trim() : prev?.AccessKey,
                        SignDetailJson = u.SignDetailJson ?? prev?.SignDetailJson,
                        FlagActive = u.FlagActive
                    });
                    idxSeq++;
                }
            }

            if (input.Elements != null)
            {
                db.TempContractElements.RemoveRange(entity.Elements);
                entity.Elements.Clear();
                int elSeq = 1;
                int ePos = 0;
                foreach (var el in input.Elements)
                {
                    var prev = (!string.IsNullOrWhiteSpace(el.ElementId)
                        ? prevElements.FirstOrDefault(x => string.Equals(x.ElementId, el.ElementId.Trim(), StringComparison.OrdinalIgnoreCase))
                        : null) ?? (ePos < prevElements.Count ? prevElements[ePos] : null);
                    ePos++;
                    var normEl = new TempContractElement
                    {
                        TempContractId = entity.Id,
                        TContractCode = entity.TContractCode,
                        ElementId = string.IsNullOrWhiteSpace(el.ElementId) ? (prev?.ElementId ?? $"TPL-EL-{elSeq}") : el.ElementId.Trim(),
                        SignByCode = string.IsNullOrWhiteSpace(el.SignByCode) ? "PARTY_A" : el.SignByCode.Trim().ToUpperInvariant(),
                        DataType = el.DataType?.Trim() ?? prev?.DataType,
                        ElementType = (el.ElementType ?? "DIGITAL").Trim().ToUpperInvariant(),
                        ParamContractCode = el.ParamContractCode?.Trim() ?? prev?.ParamContractCode,
                        ElementCode = el.ElementCode?.Trim(),
                        ElementName = el.ElementName?.Trim(),
                        ElementDes = el.ElementDes?.Trim() ?? prev?.ElementDes,
                        ElementTypeValue = el.ElementTypeValue?.Trim() ?? prev?.ElementTypeValue,
                        PageIdx = el.PageIdx <= 0 ? 1 : el.PageIdx,
                        ElementX = el.ElementX,
                        ElementY = el.ElementY,
                        ElementWidth = el.ElementWidth <= 0 ? (prev?.ElementWidth ?? 180) : el.ElementWidth,
                        ElementHeight = el.ElementHeight <= 0 ? (prev?.ElementHeight ?? 60) : el.ElementHeight,
                        PageWidth = el.PageWidth <= 0 ? (prev?.PageWidth ?? 595) : el.PageWidth,
                        PageHeight = el.PageHeight <= 0 ? (prev?.PageHeight ?? 842) : el.PageHeight,
                        ElementImageName = el.ElementImageName?.Trim() ?? prev?.ElementImageName,
                        FlagIsFilePath = el.FlagIsFilePath?.Trim() ?? prev?.FlagIsFilePath,
                        SignTypeCTS = el.SignTypeCTS?.Trim() ?? prev?.SignTypeCTS,
                        FlagActive = el.FlagActive
                    };
                    normEl.ElementJson = JsonSerializer.Serialize(new
                    {
                        normEl.ElementId,
                        normEl.SignByCode,
                        normEl.ElementType,
                        normEl.ElementCode,
                        normEl.ElementName,
                        normEl.PageIdx,
                        normEl.ElementX,
                        normEl.ElementY,
                        normEl.ElementWidth,
                        normEl.ElementHeight
                    });
                    entity.Elements.Add(normEl);
                    elSeq++;
                }
            }

            if (input.Files != null)
            {
                db.TempContractFiles.RemoveRange(entity.Files);
                entity.Files.Clear();
                int fSeq = 1;
                int fPos = 0;
                foreach (var f in input.Files.Where(x => !string.IsNullOrWhiteSpace(x.ContractFileName)))
                {
                    var prev = prevFiles.FirstOrDefault(x => string.Equals(x.ContractFileName, f.ContractFileName.Trim(), StringComparison.OrdinalIgnoreCase))
                        ?? (fPos < prevFiles.Count ? prevFiles[fPos] : null);
                    fPos++;
                    entity.Files.Add(new TempContractFile
                    {
                        TempContractId = entity.Id,
                        TContractCode = entity.TContractCode,
                        Idx = f.Idx > 0 ? f.Idx : fSeq,
                        ContractFileName = f.ContractFileName.Trim(),
                        ContractFilePath = f.ContractFilePath?.Trim(),
                        ContractFileDesc = f.ContractFileDesc?.Trim(),
                        RefDocType = f.RefDocType?.Trim() ?? prev?.RefDocType,
                        FlagPublic = f.FlagPublic,
                        FlagActive = f.FlagActive
                    });
                    fSeq++;
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            if (string.Equals(act, "copy", StringComparison.OrdinalIgnoreCase))
            {
                var copyRes = await CopyAsync(entity.Id, actor);
                if (copyRes.ok && copyRes.data != null)
                    return (true, $"Đã lưu & sao chép thành mẫu '{copyRes.data.TContractCode}'.", copyRes.data);
            }

            var saved = await GetAsync(entity.Id);
            return (true, $"Đã lưu mẫu hợp đồng '{entity.TContracName}' ({entity.TContractCode}).", saved);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, ex.Message, null);
        }
    }

    public async Task<(bool ok, string msg, TempContract? data)> CopyAsync(int id, string? actor = null)
    {
        var src = await GetAsync(id);
        if (src == null) return (false, "Không tìm thấy mẫu hợp đồng để sao chép.", null);

        var copyCode = await GenerateCodeAsync();
        var clone = new TempContract
        {
            TContractCode = copyCode,
            NetworkID = src.NetworkID,
            OrgCode = src.OrgCode,
            ContractType = src.ContractType,
            TypeId = src.TypeId,
            TContracName = $"{src.TContracName} (Bản sao)",
            ContractName = src.ContractName,
            TContractBody = src.TContractBody,
            TContractFileName = src.TContractFileName,
            TContractFilePath = src.TContractFilePath,
            TContractFileVersion = "1.0",
            FlagIsFilePath = src.FlagIsFilePath,
            FlagCreatePartnerSignFirst = src.FlagCreatePartnerSignFirst,
            FlagCheckOrderSign = src.FlagCheckOrderSign,
            FlagSysGenAccessKey = src.FlagSysGenAccessKey,
            Remark = src.Remark,
            FlagActive = true,
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "copy" : actor.Trim(),
            CreatedAt = DateTime.Now
        };
        foreach (var p in src.Parties)
            clone.Parties.Add(new TempContractParty
            {
                TContractCode = copyCode, PartyCode = p.PartyCode, CustomerCodeSys = p.CustomerCodeSys,
                CustomerCode = p.CustomerCode, CustomerName = p.CustomerName, MST = p.MST,
                CustomerAddress = p.CustomerAddress, CustomerEmail = p.CustomerEmail,
                CustomerPhoneNo = p.CustomerPhoneNo, CustomerWebsite = p.CustomerWebsite,
                BankAccountNo = p.BankAccountNo, BankCode = p.BankCode, BankName = p.BankName,
                RepresentName = p.RepresentName, RepresentPosition = p.RepresentPosition,
                Description = p.Description, FlagActive = p.FlagActive
            });
        foreach (var u in src.Users)
            clone.Users.Add(new TempContractUser
            {
                TContractCode = copyCode, PartyCode = u.PartyCode, Idx = u.Idx,
                UserCodeSysSign = u.UserCodeSysSign, UserCodeSign = u.UserCodeSign,
                UserNameSign = u.UserNameSign, UserEmail = u.UserEmail, UserPhone = u.UserPhone,
                UserZalo = u.UserZalo, SignDetailJson = u.SignDetailJson, FlagActive = u.FlagActive
            });
        foreach (var e in src.Elements)
            clone.Elements.Add(new TempContractElement
            {
                TContractCode = copyCode, ElementId = e.ElementId, SignByCode = e.SignByCode,
                DataType = e.DataType, ElementType = e.ElementType, ParamContractCode = e.ParamContractCode,
                ElementCode = e.ElementCode, ElementName = e.ElementName, ElementDes = e.ElementDes,
                ElementTypeValue = e.ElementTypeValue, PageIdx = e.PageIdx, ElementX = e.ElementX,
                ElementY = e.ElementY, ElementWidth = e.ElementWidth, ElementHeight = e.ElementHeight,
                PageWidth = e.PageWidth, PageHeight = e.PageHeight, ElementImageName = e.ElementImageName,
                FlagIsFilePath = e.FlagIsFilePath, SignTypeCTS = e.SignTypeCTS, ElementJson = e.ElementJson,
                FlagActive = e.FlagActive
            });
        foreach (var f in src.Files)
            clone.Files.Add(new TempContractFile
            {
                TContractCode = copyCode, Idx = f.Idx, ContractFileName = f.ContractFileName,
                ContractFilePath = f.ContractFilePath, ContractFileDesc = f.ContractFileDesc,
                RefDocType = f.RefDocType, FlagPublic = f.FlagPublic, FlagActive = f.FlagActive
            });

        db.TempContracts.Add(clone);
        await db.SaveChangesAsync();
        return (true, $"Đã sao chép thành mẫu '{clone.TContractCode}'.", await GetAsync(clone.Id));
    }

    public async Task<(bool ok, string msg, int count)> SetActiveAsync(List<int> ids, bool active)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn mẫu hợp đồng nào.", 0);
        var rows = await db.TempContracts.Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var r in rows)
        {
            r.FlagActive = active;
            r.UpdatedAt = DateTime.Now;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã {(active ? "kích hoạt" : "tạm dừng")} {rows.Count} mẫu hợp đồng.", rows.Count);
    }

    public async Task<(bool ok, string msg, int count)> DeleteAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn mẫu hợp đồng nào.", 0);
        var rows = await db.TempContracts.Where(x => ids.Contains(x.Id)).ToListAsync();
        if (rows.Count == 0) return (false, "Không tìm thấy mẫu hợp đồng để xóa.", 0);

        // Guard Biz LIVE VinaContract.cs:5569-5601, 6771: chặn xóa mẫu đang được hợp đồng sử dụng
        var codesLower = rows.Select(r => r.TContractCode.Trim().ToLower()).Distinct().ToList();
        var usedCodes = await db.Contracts
            .Where(c => c.TContractCode != null && codesLower.Contains(c.TContractCode.ToLower()))
            .Select(c => c.TContractCode!)
            .Distinct()
            .ToListAsync();
        if (usedCodes.Count > 0)
            return (false, $"Không thể xóa mẫu hợp đồng đang được sử dụng trong hợp đồng ({string.Join(", ", usedCodes)}) [Contract_TempContract_SaveX_TContractCodeIsUsed].", 0);

        db.TempContracts.RemoveRange(rows);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa {rows.Count} mẫu hợp đồng.", rows.Count);
    }

    public async Task<(bool ok, string msg, Contract? contract)> UseForContractAsync(int tempContractId, string? actor = null)
    {
        var tpl = await GetAsync(tempContractId);
        if (tpl == null) return (false, "Không tìm thấy mẫu hợp đồng.", null);
        if (!tpl.FlagActive) return (false, $"Mẫu hợp đồng '{tpl.TContractCode}' đã ngừng sử dụng.", null);

        var count = await db.Contracts.CountAsync() + 1;
        var code = $"CT-{DateTime.Now:yyyyMMdd}-{count:D4}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        var contractNo = $"HD-TPL-{count:D4}";
        var c = new Contract
        {
            NetworkID = tpl.NetworkID ?? "NET01",
            Code = code,
            ContractNo = contractNo,
            TContractCode = tpl.TContractCode,
            TContracName = tpl.TContracName,
            Title = string.IsNullOrWhiteSpace(tpl.ContractName) ? tpl.TContracName : tpl.ContractName,
            TypeId = tpl.TypeId,
            Body = tpl.TContractBody ?? "",
            Value = 0m,
            CurrencyCode = "VND",
            CurrencyName = "Việt Nam Đồng",
            CurrencyRate = 1m,
            ContractDate = DateTime.Now.Date,
            ContractFileName = tpl.TContractFileName,
            ContractFilePath = tpl.TContractFilePath,
            ContractFileVersion = tpl.TContractFileVersion ?? "1.0",
            FlagCreatePartnerSignFirst = tpl.FlagCreatePartnerSignFirst,
            FlagCheckOrderSign = tpl.FlagCheckOrderSign,
            FlagSysGenAccessKey = tpl.FlagSysGenAccessKey,
            FlagElement = tpl.Elements.Count > 0,
            ChannelTypeContract = "EMAIL",
            ChannelTypeOTP = "EMAIL",
            Status = ContractStatus.Draft,
            CreatedBy = string.IsNullOrWhiteSpace(actor) ? "template" : actor.Trim(),
            CreatedAt = DateTime.Now
        };

        int pOrder = 1;
        foreach (var p in tpl.Parties)
        {
            var signer = tpl.Users.FirstOrDefault(u => string.Equals(u.PartyCode, p.PartyCode, StringComparison.OrdinalIgnoreCase));
            var isA = string.Equals(p.PartyCode, "PARTY_A", StringComparison.OrdinalIgnoreCase);
            c.Parties.Add(new ContractParty
            {
                PartyCode = p.PartyCode,
                CustomerCodeSys = p.CustomerCodeSys,
                CustomerCode = p.CustomerCode,
                CustomerName = p.CustomerName,
                Name = signer?.UserNameSign ?? p.RepresentName ?? p.CustomerName ?? p.PartyCode,
                TaxCode = p.MST,
                Email = signer?.UserEmail ?? p.CustomerEmail,
                Phone = signer?.UserPhone ?? p.CustomerPhoneNo,
                ZaloUserID = signer?.UserZalo,
                CustomerAddress = p.CustomerAddress,
                CustomerWebsite = p.CustomerWebsite,
                BankCode = p.BankCode,
                BankName = p.BankName,
                BankAccountNo = p.BankAccountNo,
                RepresentName = p.RepresentName,
                RepresentPosition = p.RepresentPosition,
                Description = p.Description,
                Role = isA ? PartyRole.PartyA : PartyRole.PartyB,
                FlagOrgCreate = isA,
                SignOrder = signer?.Idx > 0 ? signer.Idx : pOrder,
                UserSignStatus = tpl.FlagCheckOrderSign && pOrder > 1 ? "NONE" : "PENDING",
                ContractPartyStatus = "PENDING"
            });
            pOrder++;
        }
        if (c.Parties.Count == 0)
            c.Parties.Add(new ContractParty { PartyCode = "PARTY_A", Name = "Bên A", Role = PartyRole.PartyA, FlagOrgCreate = true, SignOrder = 1 });

        foreach (var f in tpl.Files)
            c.Files.Add(new ContractFile
            {
                Idx = f.Idx,
                ContractFileName = f.ContractFileName,
                ContractFilePath = f.ContractFilePath,
                ContractFileDesc = f.ContractFileDesc,
                RefDocType = f.RefDocType,
                FlagPublic = f.FlagPublic,
                FlagActive = f.FlagActive
            });

        foreach (var e in tpl.Elements)
            c.Elements.Add(new ContractElement
            {
                ElementId = e.ElementId,
                PartyCode = e.SignByCode,
                ElementType = e.ElementType,
                ElementCode = e.ElementCode,
                ElementName = e.ElementName,
                ElementDes = e.ElementDes,
                PageIdx = e.PageIdx,
                ElementX = e.ElementX,
                ElementY = e.ElementY,
                ElementWidth = e.ElementWidth,
                ElementHeight = e.ElementHeight,
                ElementTypeValue = e.ElementTypeValue,
                ElementSignStatus = "PENDING"
            });

        db.Contracts.Add(c);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo hợp đồng nháp {c.ContractNo} từ mẫu {tpl.TContractCode}.", c);
    }

    public async Task<byte[]> ExportCsvAsync(TempContractSearchFilter filter)
    {
        var page = await SearchAsync(new TempContractSearchFilter
        {
            ContractName = filter.ContractName,
            ContractType = filter.ContractType,
            OrgCode = filter.OrgCode,
            FlagActive = filter.FlagActive,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            Page = 0,
            PageSize = 200
        });
        var sb = new StringBuilder();
        sb.AppendLine("TContractCode,OrgCode,TContracName,ContractName,ContractType,FlagCheckOrderSign,FlagSysGenAccessKey,FlagActive,Remark,CreatedAt");
        foreach (var t in page.Items)
        {
            static string Esc(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
            sb.AppendLine(string.Join(",",
                Esc(t.TContractCode), Esc(t.OrgCode), Esc(t.TContracName), Esc(t.ContractName),
                Esc(t.ContractType), t.FlagCheckOrderSign ? "1" : "0", t.FlagSysGenAccessKey ? "1" : "0",
                t.FlagActive ? "1" : "0", Esc(t.Remark), t.CreatedAt.ToString("yyyy-MM-dd HH:mm")));
        }
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    private async Task<string> GenerateCodeAsync()
    {
        var cnt = await db.TempContracts.CountAsync() + 1;
        return $"MHD-{DateTime.Now:yyyyMMdd}-{cnt:D3}-{Guid.NewGuid().ToString("N")[..3].ToUpper()}";
    }
}
