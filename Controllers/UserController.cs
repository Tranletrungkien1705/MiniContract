using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>Quản lý người dùng hệ thống (port 1:1 Sys_User/Index.cshtml — Sys_User).</summary>
public class UserController(IUserService svc) : Controller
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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SysUserUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, SysUserUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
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
