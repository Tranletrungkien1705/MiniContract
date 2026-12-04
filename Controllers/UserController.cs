using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>Quản lý người dùng hệ thống (port 1:1 Sys_User/Index, Create, Update, Detail — Sys_User).</summary>
public class UserController(IUserService svc, IOrgBranchService branchSvc) : Controller
{
    [HttpGet("/User")]
    [HttpGet("/User/Index")]
    [HttpGet("/Sys_User")]
    [HttpGet("/Sys_User/Index")]
    public async Task<IActionResult> Index(
        string? keyword,
        string? userType,
        string? flagActive,
        int page = 0,
        int pageSize = 15)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new UserSearchFilter
        {
            Keyword = keyword,
            UserType = userType,
            FlagActive = active,
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        return View("Index", await svc.SearchAsync(filter));
    }

    [HttpGet("/User/Create")]
    [HttpGet("/Sys_User/Create")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        return View("Create", new SysUserUpsertInput
        {
            FlagActive = true,
            FlagViewOrgCreate = true,
            FlagViewOtherOrgCreate = true,
            ACLanguage = "vi",
            ACTimeZone = "7",
            UserType = "User"
        });
    }

    [HttpPost("/User/Create")]
    [HttpPost("/Sys_User/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SysUserUpsertInput input, string? confirmPassword = null, string? returnView = null)
    {
        if (confirmPassword != null && !string.Equals(input.Password ?? "", confirmPassword, StringComparison.Ordinal))
        {
            TempData["Error"] = "Mật khẩu nhập lại (ConfirmPassword) không khớp.";
            if (string.Equals(returnView, "Create", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
                return View("Create", input);
            }
            return RedirectToAction(nameof(Index));
        }
        input.Actor = "web";
        var (ok, msg, data) = await svc.CreateAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok && string.Equals(returnView, "Create", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
            return View("Create", input);
        }
        return ok && data != null && string.Equals(returnView, "Create", StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction(nameof(Detail), new { id = data.Id })
            : RedirectToAction(nameof(Index));
    }

    [HttpGet("/User/Update/{id:int}")]
    [HttpGet("/Sys_User/Update/{id:int}")]
    public async Task<IActionResult> Update(int id)
    {
        var u = await svc.GetAsync(id);
        if (u == null) return NotFound();
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        ViewBag.UserId = u.Id;
        var input = new SysUserUpsertInput
        {
            UserCode = u.UserCode,
            UserName = u.UserName,
            PhoneNo = u.PhoneNo,
            EMail = u.EMail,
            MST = u.MST,
            OrganCode = u.OrganCode,
            DepartmentCode = u.DepartmentCode,
            DepartmentName = u.DepartmentName,
            Position = u.Position,
            UserType = u.UserType,
            Avatar = u.Avatar,
            ACId = u.ACId,
            FlagDLAdmin = u.FlagDLAdmin,
            FlagSysAdmin = u.FlagSysAdmin,
            FlagNNTAdmin = u.FlagNNTAdmin,
            FlagViewOrgCreate = u.FlagViewOrgCreate,
            FlagViewOtherOrgCreate = u.FlagViewOtherOrgCreate,
            FlagActive = u.FlagActive,
            ACLanguage = u.ACLanguage,
            ACTimeZone = u.ACTimeZone,
            Remark = u.Remark
        };
        return View("Update", input);
    }

    [HttpPost("/User/Update/{id:int}")]
    [HttpPost("/Sys_User/Update/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, SysUserUpsertInput input, string? returnView = null)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok && string.Equals(returnView, "Update", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
            ViewBag.UserId = id;
            return View("Update", input);
        }
        return string.Equals(returnView, "Update", StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction(nameof(Detail), new { id })
            : RedirectToAction(nameof(Index));
    }

    [HttpGet("/User/Detail/{id:int}")]
    [HttpGet("/Sys_User/Detail/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var u = await svc.GetAsync(id);
        if (u == null) return NotFound();
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        return View("Detail", u);
    }

    [HttpGet("/User/CheckUserExist")]
    public async Task<IActionResult> CheckUserExist(string? userCode, int? excludeId)
    {
        var code = (userCode ?? "").Trim().ToLower();
        if (string.IsNullOrWhiteSpace(code)) return Json(new { exists = false });
        var list = (await svc.SearchAsync(new UserSearchFilter { Keyword = code, PageSize = 50 })).Items;
        bool exists = list.Any(u => u.UserCode.Equals(code, StringComparison.OrdinalIgnoreCase) && u.Id != excludeId);
        return Json(new { exists });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
    {
        var (ok, msg) = await svc.ChangePasswordAsync(id, newPassword, confirmPassword);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUsers(List<int> ids)
    {
        var (ok, msg, _) = await svc.DeleteAsync(ids ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StopUsers(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveAsync(ids ?? [], false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveUsers(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveAsync(ids ?? [], true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export(string? keyword, string? userType, string? flagActive)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var bytes = await svc.ExportCsvAsync(new UserSearchFilter { Keyword = keyword, UserType = userType, FlagActive = active });
        return File(bytes, "text/csv; charset=utf-8", $"DanhSachNguoiDung-{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpGet]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Template-Sys_User.csv");
}
