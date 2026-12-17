using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public class ContractTypeSearchFilter
{
    public string? Keyword { get; set; }
    public bool? FlagActive { get; set; }
    public bool? FlagGenContractNo { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 15;
}

public record ContractTypeListItem(ContractType Type, int ContractCount);
public record ContractTypeListPage(List<ContractTypeListItem> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public class ContractTypeUpsertInput
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? BodyTemplate { get; set; }
    public bool? FlagActive { get; set; }
    public bool? FlagGenContractNo { get; set; }
    public string? TypefixCode { get; set; }
    public string? TypefixInput { get; set; }
    public int? SeqNumberLength { get; set; }
    public bool? FlagEmailContract { get; set; }
    public bool? FlagSMSContract { get; set; }
    public bool? FlagZaloContract { get; set; }
    public bool? FlagEmailOTP { get; set; }
    public bool? FlagSMSOTP { get; set; }
    public bool? FlagZaloOTP { get; set; }
    public string? FormCodeEmailContract { get; set; }
    public string? FormCodeSMSContract { get; set; }
    public string? FormCodeContractUserID { get; set; }
    public string? FormCodeContractPhone { get; set; }
    public string? FormCodeEmailOTP { get; set; }
    public string? FormCodeSMSOTP { get; set; }
    public string? FormCodeZaloOTP { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public interface IContractTypeService
{
    Task<ContractTypeListPage> SearchAsync(ContractTypeSearchFilter filter);
    Task<ContractType?> GetAsync(int id);
    Task<ContractType?> GetByCodeAsync(string code);
    Task<int> GetContractCountAsync(int typeId);
    Task<(bool ok, string msg, ContractType? data)> CreateAsync(ContractTypeUpsertInput input);
    Task<(bool ok, string msg, ContractType? data)> UpdateAsync(int id, ContractTypeUpsertInput input);
    Task<(bool ok, string msg, ContractType? data)> PatchAsync(int id, ContractTypeUpsertInput input);
    Task<(bool ok, string msg)> DeleteAsync(int id);
    Task<(bool ok, string msg, int count)> DeleteMultiAsync(List<int> ids);
    Task<(bool ok, string msg, int added, int skipped)> ImportRowsAsync(List<ContractTypeUpsertInput> rows);
    Task<byte[]> ExportCsvAsync(ContractTypeSearchFilter filter);
    byte[] ExportTemplateCsv();
    Task<string?> SuggestContractNoAsync(int typeId);
}

/// <summary>Dịch vụ quản lý Loại hợp đồng (port 1:1 Mst_ContractType + Mst_ContractTypeDtl + Mst_ContractTypeContractNo).</summary>
public class ContractTypeService(AppDbContext db) : IContractTypeService
{
    // Chuẩn Mst_ContractType/Update.cshtml:182: chữ cái không dấu (A-Z, a-z), số (0-9), ký tự Đ | \ / - _
    private static readonly Regex TypefixRegex = new(@"^[A-Za-z0-9Đđ|\\/\-_]+$", RegexOptions.Compiled);

    public async Task<ContractTypeListPage> SearchAsync(ContractTypeSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 15;

        var query = db.ContractTypes.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pat = $"%{filter.Keyword.Trim()}%";
            query = query.Where(x =>
                (x.Code != null && EF.Functions.Like(x.Code, pat)) ||
                EF.Functions.Like(x.Name, pat) ||
                (x.Description != null && EF.Functions.Like(x.Description, pat)));
        }
        if (filter.FlagActive.HasValue)
            query = query.Where(x => x.FlagActive == filter.FlagActive.Value);
        if (filter.FlagGenContractNo.HasValue)
            query = query.Where(x => x.FlagGenContractNo == filter.FlagGenContractNo.Value);

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;

        var rows = await query
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var ids = rows.Select(r => r.Id).ToList();
        var counts = await db.Contracts
            .Where(c => c.TypeId.HasValue && ids.Contains(c.TypeId.Value))
            .GroupBy(c => c.TypeId!.Value)
            .Select(g => new { TypeId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TypeId, x => x.Count);

        var items = rows.Select(r => new ContractTypeListItem(r, counts.GetValueOrDefault(r.Id, 0))).ToList();
        return new ContractTypeListPage(items, page, pageSize, totalCount, totalPages);
    }

    public Task<ContractType?> GetAsync(int id) => db.ContractTypes.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<ContractType?> GetByCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var lower = code.Trim().ToLower();
        return await db.ContractTypes.FirstOrDefaultAsync(x => x.Code != null && x.Code.ToLower() == lower);
    }

    public Task<int> GetContractCountAsync(int typeId)
        => db.Contracts.CountAsync(c => c.TypeId == typeId);

    public async Task<(bool ok, string msg, ContractType? data)> CreateAsync(ContractTypeUpsertInput input)
    {
        var code = (input.Code ?? "").Trim().ToUpperInvariant();
        var name = (input.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, "Mã loại hợp đồng (ContractType) không được trống!", null);
        if (code.Length > 50)
            return (false, "Mã loại hợp đồng không được vượt quá 50 ký tự.", null);
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Tên loại hợp đồng (ContractTypeName) không được trống!", null);

        var lower = code.ToLower();
        if (await db.ContractTypes.AnyAsync(x => x.Code != null && x.Code.ToLower() == lower))
            return (false, $"Mã loại hợp đồng '{code}' đã tồn tại (ErrVinaContract.Mst_ContractType_CheckDB_OrganExist).", null);

        bool genNo = input.FlagGenContractNo ?? false;
        var errNo = ValidateContractNoConfig(genNo, input.TypefixCode, input.TypefixInput, input.SeqNumberLength);
        if (errNo != null) return (false, errNo, null);

        var entity = new ContractType
        {
            NetworkID = "NET01",
            Code = code,
            Name = name,
            Description = input.Description?.Trim(),
            BodyTemplate = input.BodyTemplate?.Trim(),
            FlagActive = input.FlagActive ?? true,
            FlagGenContractNo = genNo,
            TypefixCode = genNo ? (input.TypefixCode ?? "PREFIX").Trim().ToUpperInvariant() : null,
            TypefixInput = genNo ? input.TypefixInput?.Trim() : null,
            SeqNumberLength = genNo ? input.SeqNumberLength : null,
            FlagEmailContract = input.FlagEmailContract ?? true,
            FlagSMSContract = input.FlagSMSContract ?? false,
            FlagZaloContract = input.FlagZaloContract ?? false,
            FlagEmailOTP = input.FlagEmailOTP ?? true,
            FlagSMSOTP = input.FlagSMSOTP ?? false,
            FlagZaloOTP = input.FlagZaloOTP ?? false,
            FormCodeEmailContract = input.FormCodeEmailContract?.Trim(),
            FormCodeSMSContract = input.FormCodeSMSContract?.Trim(),
            FormCodeContractUserID = input.FormCodeContractUserID?.Trim(),
            FormCodeContractPhone = input.FormCodeContractPhone?.Trim(),
            FormCodeEmailOTP = input.FormCodeEmailOTP?.Trim(),
            FormCodeSMSOTP = input.FormCodeSMSOTP?.Trim(),
            FormCodeZaloOTP = input.FormCodeZaloOTP?.Trim(),
            Remark = input.Remark?.Trim(),
            CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
            CreatedAt = DateTime.Now
        };
        db.ContractTypes.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Tạo mới loại hợp đồng '{entity.Name}' ({entity.Code}) thành công!", entity);
    }

    public Task<(bool ok, string msg, ContractType? data)> UpdateAsync(int id, ContractTypeUpsertInput input)
        => PatchAsync(id, input);

    public async Task<(bool ok, string msg, ContractType? data)> PatchAsync(int id, ContractTypeUpsertInput input)
    {
        var entity = await GetAsync(id);
        if (entity == null) return (false, "Không tìm thấy loại hợp đồng.", null);

        var nextName = input.Name != null ? input.Name.Trim() : entity.Name;
        if (string.IsNullOrWhiteSpace(nextName))
            return (false, "Tên loại hợp đồng (ContractTypeName) không được trống!", null);

        var nextGenNo = input.FlagGenContractNo ?? entity.FlagGenContractNo;
        var nextTypefixCode = input.TypefixCode != null ? input.TypefixCode.Trim().ToUpperInvariant() : entity.TypefixCode;
        var nextTypefixInput = input.TypefixInput != null ? input.TypefixInput.Trim() : entity.TypefixInput;
        var nextSeqLen = input.SeqNumberLength ?? entity.SeqNumberLength;

        var errNo = ValidateContractNoConfig(nextGenNo, nextTypefixCode, nextTypefixInput, nextSeqLen);
        if (errNo != null) return (false, errNo, null);

        entity.Name = nextName;
        if (input.Description != null) entity.Description = input.Description.Trim();
        if (input.BodyTemplate != null) entity.BodyTemplate = input.BodyTemplate.Trim();
        if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;

        entity.FlagGenContractNo = nextGenNo;
        entity.TypefixCode = nextGenNo ? nextTypefixCode : null;
        entity.TypefixInput = nextGenNo ? nextTypefixInput : null;
        entity.SeqNumberLength = nextGenNo ? nextSeqLen : null;

        if (input.FlagEmailContract.HasValue) entity.FlagEmailContract = input.FlagEmailContract.Value;
        if (input.FlagSMSContract.HasValue) entity.FlagSMSContract = input.FlagSMSContract.Value;
        if (input.FlagZaloContract.HasValue) entity.FlagZaloContract = input.FlagZaloContract.Value;
        if (input.FlagEmailOTP.HasValue) entity.FlagEmailOTP = input.FlagEmailOTP.Value;
        if (input.FlagSMSOTP.HasValue) entity.FlagSMSOTP = input.FlagSMSOTP.Value;
        if (input.FlagZaloOTP.HasValue) entity.FlagZaloOTP = input.FlagZaloOTP.Value;

        if (input.FormCodeEmailContract != null) entity.FormCodeEmailContract = input.FormCodeEmailContract.Trim();
        if (input.FormCodeSMSContract != null) entity.FormCodeSMSContract = input.FormCodeSMSContract.Trim();
        if (input.FormCodeContractUserID != null) entity.FormCodeContractUserID = input.FormCodeContractUserID.Trim();
        if (input.FormCodeContractPhone != null) entity.FormCodeContractPhone = input.FormCodeContractPhone.Trim();
        if (input.FormCodeEmailOTP != null) entity.FormCodeEmailOTP = input.FormCodeEmailOTP.Trim();
        if (input.FormCodeSMSOTP != null) entity.FormCodeSMSOTP = input.FormCodeSMSOTP.Trim();
        if (input.FormCodeZaloOTP != null) entity.FormCodeZaloOTP = input.FormCodeZaloOTP.Trim();
        if (input.Remark != null) entity.Remark = input.Remark.Trim();

        entity.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        entity.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        return (true, $"Cập nhật loại hợp đồng '{entity.Name}' thành công!", entity);
    }

    public async Task<(bool ok, string msg)> DeleteAsync(int id)
    {
        var entity = await GetAsync(id);
        if (entity == null) return (false, "Không tìm thấy loại hợp đồng.");
        if (await db.Contracts.AnyAsync(c => c.TypeId == id))
            return (false, $"Loại hợp đồng '{entity.Name}' đang được sử dụng trong hợp đồng, không thể xóa (ErrVinaContract.Mst_ContractType_Delete_ContractTypeUsed).");

        db.ContractTypes.Remove(entity);
        await db.SaveChangesAsync();
        return (true, $"Xoá loại hợp đồng '{entity.Name}' thành công!");
    }

    public async Task<(bool ok, string msg, int count)> DeleteMultiAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn loại hợp đồng nào.", 0);
        var items = await db.ContractTypes.Where(x => ids.Contains(x.Id)).ToListAsync();
        int deleted = 0;
        var blocked = new List<string>();
        foreach (var item in items)
        {
            if (await db.Contracts.AnyAsync(c => c.TypeId == item.Id))
            {
                blocked.Add(item.Code ?? item.Name);
                continue;
            }
            db.ContractTypes.Remove(item);
            deleted++;
        }
        if (deleted > 0) await db.SaveChangesAsync();
        if (deleted == 0)
            return (false, $"Không xóa được: loại hợp đồng đang được sử dụng ({string.Join(", ", blocked)}).", 0);
        var note = blocked.Count > 0 ? $" (bỏ qua {blocked.Count} loại đang dùng: {string.Join(", ", blocked)})" : "";
        return (true, $"Đã xóa {deleted} loại hợp đồng{note}.", deleted);
    }

    public async Task<(bool ok, string msg, int added, int skipped)> ImportRowsAsync(List<ContractTypeUpsertInput> rows)
    {
        if (rows == null || rows.Count == 0) return (false, "Danh sách import trống.", 0, 0);
        int added = 0, skipped = 0;
        foreach (var r in rows)
        {
            var (ok, _, _) = await CreateAsync(r);
            if (ok) added++; else skipped++;
        }
        return (added > 0, $"Import loại hợp đồng: thêm {added}, bỏ qua {skipped}.", added, skipped);
    }

    public async Task<byte[]> ExportCsvAsync(ContractTypeSearchFilter filter)
    {
        filter.Page = 0;
        filter.PageSize = 200;
        var page = await SearchAsync(filter);
        var sb = new StringBuilder();
        sb.AppendLine("ContractType,ContractTypeName,Description,FlagActive,FlagGenContractNo,TypefixCode,TypefixInput,SeqNumberLength,FlagEmailContract,FlagSMSContract,FlagZaloContract,FlagEmailOTP,FlagSMSOTP,FlagZaloOTP");
        foreach (var item in page.Items)
        {
            var t = item.Type;
            sb.AppendLine(string.Join(",",
                CsvEsc(t.Code), CsvEsc(t.Name), CsvEsc(t.Description),
                t.FlagActive ? "1" : "0",
                t.FlagGenContractNo ? "1" : "0",
                CsvEsc(t.TypefixCode), CsvEsc(t.TypefixInput), t.SeqNumberLength?.ToString() ?? "",
                t.FlagEmailContract ? "1" : "0", t.FlagSMSContract ? "1" : "0", t.FlagZaloContract ? "1" : "0",
                t.FlagEmailOTP ? "1" : "0", t.FlagSMSOTP ? "1" : "0", t.FlagZaloOTP ? "1" : "0"));
        }
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    public byte[] ExportTemplateCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("ContractType,ContractTypeName,Description,FlagGenContractNo,TypefixCode,TypefixInput,SeqNumberLength,FlagActive");
        sb.AppendLine("NT,Hợp đồng nguyên tắc,Hợp đồng nguyên tắc mua bán hàng hóa,1,PREFIX,NT-2026-,4,1");
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    public async Task<string?> SuggestContractNoAsync(int typeId)
    {
        var ct = await GetAsync(typeId);
        if (ct == null || !ct.FlagGenContractNo || string.IsNullOrWhiteSpace(ct.TypefixInput))
            return null;
        int len = ct.SeqNumberLength is > 0 and <= 9 ? ct.SeqNumberLength.Value : 4;
        int existing = await db.Contracts.CountAsync(c => c.TypeId == typeId);
        var fix = ct.TypefixInput.Trim();
        int seq = existing + 1;
        while (true)
        {
            var num = seq.ToString().PadLeft(len, '0');
            var candidate = string.Equals(ct.TypefixCode, "POSTFIX", StringComparison.OrdinalIgnoreCase)
                ? $"{num}{fix}"
                : $"{fix}{num}";
            var lower = candidate.ToLower();
            if (!await db.Contracts.AnyAsync(c => c.ContractNo != null && c.ContractNo.ToLower() == lower))
                return candidate;
            seq++;
        }
    }

    private static string? ValidateContractNoConfig(bool flagGen, string? typefixCode, string? typefixInput, int? seqLen)
    {
        if (!flagGen) return null;
        var mode = (typefixCode ?? "").Trim().ToUpperInvariant();
        if (mode is not ("PREFIX" or "POSTFIX"))
            return "Kiểu sinh số HĐ/TL phải chọn Tiền tố (PREFIX) hoặc Hậu tố (POSTFIX).";
        if (string.IsNullOrWhiteSpace(typefixInput))
            return "Tiền tố/Hậu tố (TypefixInput) không được trống khi bật tự sinh số HĐ/TL.";
        var fix = typefixInput.Trim();
        if (!TypefixRegex.IsMatch(fix))
            return "Tiền tố/Hậu tố chỉ hỗ trợ chữ cái không dấu (A-Z, a-z), chữ số (0-9) và các ký tự: Đ | \\ / - _";
        if (seqLen is null or < 1 or > 9)
            return "Độ dài số tuần tự (SeqNumberLength) phải từ 1 đến 9.";
        if (fix.Length + seqLen.Value > 50)
            return "Độ dài số hợp đồng sinh tự động không được vượt quá 50 ký tự.";
        return null;
    }

    private static string CsvEsc(string? s)
        => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
