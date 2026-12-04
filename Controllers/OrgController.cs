using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Quản lý tổ chức (multi-tenant) &amp; Chi nhánh/Đơn vị (port 1:1 Mst_Organization/Index &amp; Update — Mst_NNT + Mst_OrgSignConfig).
/// </summary>
public class OrgController(AppDbContext db, IOrgBranchService branchSvc) : Controller
{
    [HttpGet("/Org")]
    [HttpGet("/Org/Index")]
    [HttpGet("/Mst_Organization")]
    [HttpGet("/Mst_Organization/Index")]
    public async Task<IActionResult> Index(string? mst, string? name, string? flagActive, int page = 0, int pageSize = 15)
    {
        var orgs = await db.Orgs.IgnoreQueryFilters().OrderBy(o => o.CreatedAt).ToListAsync();
        Request.Cookies.TryGetValue(TenantContext.CookieName, out var curKey);
        ViewBag.CurrentKey = curKey ?? TenantContext.DefaultApiKey;

        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new OrgBranchSearchFilter { Mst = mst, Name = name, FlagActive = active, Page = page, PageSize = pageSize };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.Branches = await branchSvc.SearchAsync(filter);
        return View("Index", orgs);
    }

    // ── Multi-tenant Org switching ───────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) { TempData["Error"] = "Cần tên tổ chức."; return RedirectToAction(nameof(Index)); }
        var org = new Org { Name = name.Trim(), ApiKey = "ctr_" + Guid.NewGuid().ToString("N") };
        db.Orgs.Add(org);
        await db.SaveChangesAsync();
        SetOrgCookies(org.ApiKey, org.Name);
        TempData["Success"] = $"Đã tạo & chuyển sang tổ chức \"{org.Name}\". Dữ liệu hợp đồng cô lập riêng.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch(string apiKey)
    {
        var org = await db.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.ApiKey == apiKey);
        if (org == null) { TempData["Error"] = "Không tìm thấy tổ chức."; return RedirectToAction(nameof(Index)); }
        SetOrgCookies(org.ApiKey, org.Name);
        TempData["Success"] = $"Đang xem tổ chức \"{org.Name}\".";
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Reset()
    {
        Response.Cookies.Delete(TenantContext.CookieName);
        Response.Cookies.Delete("org_name");
        TempData["Success"] = "Đã về tổ chức mặc định (Demo Contract).";
        return RedirectToAction("Index", "Home");
    }

    // ── Mst_Organization/Create: Tạo mới Chi nhánh / Đơn vị (Mst_NNT) ─
    [HttpGet("/Org/Create")]
    [HttpGet("/Mst_Organization/Create")]
    public async Task<IActionResult> CreateBranch()
    {
        ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
        return View("Create", new OrgBranchUpsertInput { FlagActive = true, SignType = "USBTOKEN", BizType = "DN", PresentIDType = "CCCD" });
    }

    [HttpPost("/Org/CreateBranch")]
    [HttpPost("/Mst_Organization/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBranch(OrgBranchUpsertInput input, OrgSignConfigInput? initSignConfig = null, string? returnView = null)
    {
        input.Actor = "web";
        var (ok, msg, data) = await branchSvc.CreateAsync(input);
        if (!ok)
        {
            TempData["Error"] = msg;
            if (string.Equals(returnView, "Create", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.Branches = (await branchSvc.SearchAsync(new OrgBranchSearchFilter { PageSize = 100 })).Items;
                return View("Create", input);
            }
            return RedirectToAction(nameof(Index));
        }

        if (data != null && initSignConfig != null &&
            (!string.IsNullOrWhiteSpace(initSignConfig.CANumber) ||
             !string.IsNullOrWhiteSpace(initSignConfig.ServerSignFilePath) ||
             !string.IsNullOrWhiteSpace(initSignConfig.RemoteSignAgreementUUID)))
        {
            initSignConfig.SignType ??= data.SignType;
            initSignConfig.Actor = "web";
            var (scOk, scMsg, _) = await branchSvc.SaveSignConfigAsync(data.Id, initSignConfig);
            TempData[scOk ? "Success" : "Error"] = scOk ? $"{msg} Đã lưu kèm cấu hình CKS." : $"{msg} (Lưu ý CKS: {scMsg})";
        }
        else
        {
            TempData["Success"] = msg;
        }
        return data != null ? RedirectToAction(nameof(Detail), new { id = data.Id }) : RedirectToAction(nameof(Index));
    }

    // ── Mst_Organization/Detail: Chi tiết Chi nhánh & CKS ────────────
    [HttpGet("/Org/Detail/{id:int}")]
    [HttpGet("/Mst_Organization/Detail/{id:int}")]
    public async Task<IActionResult> Detail(int id)
    {
        var branch = await branchSvc.GetAsync(id);
        if (branch == null) return NotFound();
        return View("Detail", branch);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleBranchActive(int id, bool active)
    {
        var (ok, msg) = await branchSvc.SetActiveAsync(id, active);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export(string? mst, string? name, string? flagActive)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var bytes = await branchSvc.ExportCsvAsync(new OrgBranchSearchFilter { Mst = mst, Name = name, FlagActive = active });
        return File(bytes, "text/csv; charset=utf-8", $"DanhSachChiNhanh-{DateTime.Now:yyyyMMdd}.csv");
    }

    // ── Mst_Organization/Update: Chi tiết Chi nhánh & CKS ────────────
    [HttpGet("/Org/Update/{id:int?}")]
    [HttpGet("/Mst_Organization/Update/{id:int?}")]
    public async Task<IActionResult> Update(int? id, string? mst)
    {
        OrgBranch? branch = null;
        if (id.HasValue && id.Value > 0) branch = await branchSvc.GetAsync(id.Value);
        else if (!string.IsNullOrWhiteSpace(mst)) branch = await branchSvc.GetByMstAsync(mst);
        else
        {
            var page = await branchSvc.SearchAsync(new OrgBranchSearchFilter { Page = 0, PageSize = 1 });
            branch = page.Items.FirstOrDefault();
        }
        if (branch == null)
        {
            TempData["Error"] = "Không tìm thấy chi nhánh / đơn vị.";
            return RedirectToAction(nameof(Index));
        }
        return View("Update", branch);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, OrgBranchUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await branchSvc.UpdateAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Update), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSignConfig(int branchId, OrgSignConfigInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await branchSvc.SaveSignConfigAsync(branchId, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Update), new { id = branchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSignConfig(int branchId, int configId)
    {
        var (ok, msg) = await branchSvc.DeleteSignConfigAsync(branchId, configId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Update), new { id = branchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult EGetCert(string mst, string? signType, string? caNumber)
    {
        var res = branchSvc.InspectCert(mst, signType, caNumber);
        return res.Ok ? Json(res) : BadRequest(res);
    }

    private void SetOrgCookies(string apiKey, string name)
    {
        var opt = new CookieOptions { HttpOnly = false, IsEssential = true, Expires = DateTimeOffset.UtcNow.AddDays(30) };
        Response.Cookies.Append(TenantContext.CookieName, apiKey, opt);
        Response.Cookies.Append("org_name", name, opt);
    }
}
