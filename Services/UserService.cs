using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public class UserSearchFilter
{
    public string? Keyword { get; set; }
    public string? UserType { get; set; }
    public bool? FlagActive { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 15;
}

public record UserListPage(List<SysUser> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public class SysUserUpsertInput
{
    public string? UserCode { get; set; }
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? PhoneNo { get; set; }
    public string? EMail { get; set; }
    public string? MST { get; set; }
    public string? OrganCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? DepartmentName { get; set; }
    public string? Position { get; set; }
    public string? UserType { get; set; }
    public string? Avatar { get; set; }
    public string? ACId { get; set; }
    public bool? FlagDLAdmin { get; set; }
    public bool? FlagSysAdmin { get; set; }
    public bool? FlagNNTAdmin { get; set; }
    public bool? FlagViewOrgCreate { get; set; }
    public bool? FlagViewOtherOrgCreate { get; set; }
    public bool? FlagActive { get; set; }
    public string? ACLanguage { get; set; }
    public string? ACTimeZone { get; set; }
    public string? Remark { get; set; }
    public string? Actor { get; set; }
}

public interface IUserService
{
    Task<UserListPage> SearchAsync(UserSearchFilter filter);
    Task<SysUser?> GetAsync(int id);
    Task<(bool ok, string msg, SysUser? data)> CreateAsync(SysUserUpsertInput input);
    Task<(bool ok, string msg, SysUser? data)> UpdateAsync(int id, SysUserUpsertInput input);
    Task<(bool ok, string msg)> ChangePasswordAsync(int id, string newPassword, string confirmPassword);
    Task<(bool ok, string msg, int count)> DeleteAsync(List<int> ids);
    Task<(bool ok, string msg, int count)> SetActiveAsync(List<int> ids, bool active);
    Task<byte[]> ExportCsvAsync(UserSearchFilter filter);
    byte[] ExportTemplateCsv();
}

public class UserService(AppDbContext db) : IUserService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<UserListPage> SearchAsync(UserSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 15;

        var query = db.SysUsers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pat = $"%{filter.Keyword.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.UserCode, pat) ||
                EF.Functions.Like(x.UserName, pat) ||
                (x.EMail != null && EF.Functions.Like(x.EMail, pat)) ||
                (x.PhoneNo != null && EF.Functions.Like(x.PhoneNo, pat)) ||
                (x.MST != null && EF.Functions.Like(x.MST, pat)));
        }
        if (!string.IsNullOrWhiteSpace(filter.UserType))
        {
            var ut = filter.UserType.Trim();
            query = query.Where(x => x.UserType == ut);
        }
        if (filter.FlagActive.HasValue)
            query = query.Where(x => x.FlagActive == filter.FlagActive.Value);

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new UserListPage(items, page, pageSize, totalCount, totalPages);
    }

    public Task<SysUser?> GetAsync(int id) => db.SysUsers.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, SysUser? data)> CreateAsync(SysUserUpsertInput input)
    {
        var code = (input.UserCode ?? "").Trim();
        var name = (input.UserName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, "Mã người dùng (UserCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, "Họ tên người dùng (UserName) không được trống.", null);
        if (!string.IsNullOrWhiteSpace(input.EMail) && !EmailRegex.IsMatch(input.EMail.Trim()))
            return (false, "Email người dùng không đúng định dạng.", null);

        var pwd = (input.Password ?? "").Trim();
        if (pwd.Length < 6)
            return (false, "Mật khẩu khởi tạo phải có ít nhất 6 ký tự.", null);

        var lowerCode = code.ToLower();
        if (await db.SysUsers.AnyAsync(x => x.UserCode.ToLower() == lowerCode))
            return (false, $"Mã người dùng '{code}' đã tồn tại.", null);

        var userType = NormalizeUserType(input.UserType);
        var entity = new SysUser
        {
            NetworkID = "NET01",
            UserCode = code,
            UserName = name,
            UserPasswordHash = HashPassword(pwd),
            PhoneNo = input.PhoneNo?.Trim(),
            EMail = (input.EMail ?? (EmailRegex.IsMatch(code) ? code : null))?.Trim(),
            MST = input.MST?.Trim(),
            OrganCode = input.OrganCode?.Trim() ?? input.MST?.Trim(),
            DepartmentCode = input.DepartmentCode?.Trim(),
            DepartmentName = input.DepartmentName?.Trim(),
            Position = input.Position?.Trim(),
            UserType = userType,
            Avatar = input.Avatar?.Trim(),
            ACId = input.ACId?.Trim(),
            UUID = Guid.NewGuid().ToString("N"),
            FlagDLAdmin = input.FlagDLAdmin ?? false,
            FlagSysAdmin = input.FlagSysAdmin ?? (userType == "Admin"),
            FlagNNTAdmin = input.FlagNNTAdmin ?? (userType is "Admin" or "Manager"),
            FlagViewOrgCreate = input.FlagViewOrgCreate ?? true,
            FlagViewOtherOrgCreate = input.FlagViewOtherOrgCreate ?? true,
            FlagActive = input.FlagActive ?? true,
            ACLanguage = string.IsNullOrWhiteSpace(input.ACLanguage) ? "vi" : input.ACLanguage.Trim(),
            ACTimeZone = string.IsNullOrWhiteSpace(input.ACTimeZone) ? "7" : input.ACTimeZone.Trim(),
            Remark = input.Remark?.Trim(),
            CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
            CreatedAt = DateTime.Now
        };
        db.SysUsers.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo người dùng '{entity.UserName}' ({entity.UserCode}).", entity);
    }

    public async Task<(bool ok, string msg, SysUser? data)> UpdateAsync(int id, SysUserUpsertInput input)
    {
        var entity = await GetAsync(id);
        if (entity == null) return (false, "Không tìm thấy người dùng.", null);

        var code = input.UserCode != null ? input.UserCode.Trim() : entity.UserCode;
        var name = input.UserName != null ? input.UserName.Trim() : entity.UserName;
        if (string.IsNullOrWhiteSpace(code)) return (false, "Mã người dùng (UserCode) không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, "Họ tên người dùng (UserName) không được trống.", null);
        if (!string.IsNullOrWhiteSpace(input.EMail) && !EmailRegex.IsMatch(input.EMail.Trim()))
            return (false, "Email người dùng không đúng định dạng.", null);

        var lowerCode = code.ToLower();
        if (await db.SysUsers.AnyAsync(x => x.Id != id && x.UserCode.ToLower() == lowerCode))
            return (false, $"Mã người dùng '{code}' đã tồn tại ở tài khoản khác.", null);

        entity.UserCode = code;
        entity.UserName = name;
        if (input.PhoneNo != null) entity.PhoneNo = input.PhoneNo.Trim();
        if (input.EMail != null) entity.EMail = input.EMail.Trim();
        if (input.MST != null) entity.MST = input.MST.Trim();
        if (input.OrganCode != null) entity.OrganCode = input.OrganCode.Trim();
        if (input.DepartmentCode != null) entity.DepartmentCode = input.DepartmentCode.Trim();
        if (input.DepartmentName != null) entity.DepartmentName = input.DepartmentName.Trim();
        if (input.Position != null) entity.Position = input.Position.Trim();
        if (!string.IsNullOrWhiteSpace(input.UserType)) entity.UserType = NormalizeUserType(input.UserType);
        if (input.Avatar != null) entity.Avatar = input.Avatar.Trim();
        if (input.ACId != null) entity.ACId = input.ACId.Trim();
        if (input.FlagDLAdmin.HasValue) entity.FlagDLAdmin = input.FlagDLAdmin.Value;
        if (input.FlagSysAdmin.HasValue) entity.FlagSysAdmin = input.FlagSysAdmin.Value;
        if (input.FlagNNTAdmin.HasValue) entity.FlagNNTAdmin = input.FlagNNTAdmin.Value;
        if (input.FlagViewOrgCreate.HasValue) entity.FlagViewOrgCreate = input.FlagViewOrgCreate.Value;
        if (input.FlagViewOtherOrgCreate.HasValue) entity.FlagViewOtherOrgCreate = input.FlagViewOtherOrgCreate.Value;
        if (input.FlagActive.HasValue) entity.FlagActive = input.FlagActive.Value;
        if (input.ACLanguage != null) entity.ACLanguage = input.ACLanguage.Trim();
        if (input.ACTimeZone != null) entity.ACTimeZone = input.ACTimeZone.Trim();
        if (input.Remark != null) entity.Remark = input.Remark.Trim();
        if (!string.IsNullOrWhiteSpace(input.Password))
        {
            if (input.Password.Trim().Length < 6) return (false, "Mật khẩu mới phải có ít nhất 6 ký tự.", null);
            entity.UserPasswordHash = HashPassword(input.Password.Trim());
        }
        entity.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
        entity.UpdatedAt = DateTime.Now;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật người dùng '{entity.UserName}'.", entity);
    }

    public async Task<(bool ok, string msg)> ChangePasswordAsync(int id, string newPassword, string confirmPassword)
    {
        var entity = await GetAsync(id);
        if (entity == null) return (false, "Không tìm thấy người dùng.");
        var pwd = (newPassword ?? "").Trim();
        if (pwd.Length < 6) return (false, "Mật khẩu mới phải có ít nhất 6 ký tự.");
        if (!string.Equals(pwd, (confirmPassword ?? "").Trim(), StringComparison.Ordinal))
            return (false, "Mật khẩu xác nhận không khớp.");
        entity.UserPasswordHash = HashPassword(pwd);
        entity.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, $"Đã đổi mật khẩu cho người dùng '{entity.UserCode}'.");
    }

    public async Task<(bool ok, string msg, int count)> DeleteAsync(List<int> ids)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn người dùng nào.", 0);
        var items = await db.SysUsers.Where(x => ids.Contains(x.Id)).ToListAsync();
        if (items.Count == 0) return (false, "Không tìm thấy người dùng để xóa.", 0);
        db.SysUsers.RemoveRange(items);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa {items.Count} người dùng.", items.Count);
    }

    public async Task<(bool ok, string msg, int count)> SetActiveAsync(List<int> ids, bool active)
    {
        if (ids == null || ids.Count == 0) return (false, "Chưa chọn người dùng nào.", 0);
        var items = await db.SysUsers.Where(x => ids.Contains(x.Id)).ToListAsync();
        foreach (var u in items) { u.FlagActive = active; u.UpdatedAt = DateTime.Now; }
        await db.SaveChangesAsync();
        return (true, active ? $"Đã kích hoạt {items.Count} người dùng." : $"Đã khóa {items.Count} người dùng.", items.Count);
    }

    public async Task<byte[]> ExportCsvAsync(UserSearchFilter filter)
    {
        filter.Page = 0;
        filter.PageSize = 200;
        var page = await SearchAsync(filter);
        var sb = new StringBuilder();
        sb.AppendLine("UserCode,UserName,EMail,PhoneNo,Position,UserType,MST,FlagSysAdmin,FlagViewOrgCreate,FlagViewOtherOrgCreate,FlagActive");
        foreach (var u in page.Items)
        {
            sb.AppendLine(string.Join(",",
                CsvEsc(u.UserCode), CsvEsc(u.UserName), CsvEsc(u.EMail), CsvEsc(u.PhoneNo),
                CsvEsc(u.Position), CsvEsc(u.UserType), CsvEsc(u.MST),
                u.FlagSysAdmin ? "1" : "0", u.FlagViewOrgCreate ? "1" : "0",
                u.FlagViewOtherOrgCreate ? "1" : "0", u.FlagActive ? "1" : "0"));
        }
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    public byte[] ExportTemplateCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine("UserCode,UserName,EMail,PhoneNo,Position,UserType,MST");
        sb.AppendLine("nv01@htc.vn,Nguyễn Văn Mẫu,nv01@htc.vn,0901234567,Chuyên viên,User,0100112233");
        return new UTF8Encoding(true).GetBytes(sb.ToString());
    }

    public static string HashPassword(string raw)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("mc:" + raw)));

    private static string NormalizeUserType(string? raw)
    {
        var v = (raw ?? "User").Trim();
        if (v.Equals("Admin", StringComparison.OrdinalIgnoreCase)) return "Admin";
        if (v.Equals("Manager", StringComparison.OrdinalIgnoreCase)) return "Manager";
        return "User";
    }

    private static string CsvEsc(string? s)
        => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
