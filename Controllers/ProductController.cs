using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Quản lý hàng hóa 1:1 Mst_Product:
/// - BindDataMst_Product.cshtml (Danh sách & lọc hàng hóa)
/// - ProductInformation.cshtml (Tạo mới hàng hóa + popups)
/// - ProductInformation_Update.cshtml (Cập nhật hàng hóa + đơn vị quy đổi L2PRD + popups)
/// </summary>
public class ProductController(IProductService svc) : Controller
{
    [HttpGet("/Product")]
    [HttpGet("/Product/Index")]
    [HttpGet("/Mst_Product")]
    [HttpGet("/Mst_Product/Index")]
    public async Task<IActionResult> Index(
        string? keyword,
        string? productCodeUserName,
        string? productGrpCode,
        string? types,
        string? flagActive,
        string? attrCode,
        string? attrValue,
        int page = 0,
        int pageSize = 10)
    {
        var kw = string.IsNullOrWhiteSpace(keyword) ? productCodeUserName : keyword;
        var filter = BuildFilter(kw, productGrpCode, types, flagActive, attrCode, attrValue, page, pageSize);
        ViewBag.Filter = filter;
        ViewBag.Lookups = await svc.GetLookupsAsync();
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.AttrCode = attrCode ?? "";
        ViewBag.AttrValue = attrValue ?? "";
        var data = await svc.SearchAsync(filter);
        return View("BindDataMst_Product", data);
    }

    // Route chuẩn cho màn BindDataMst_Product.cshtml
    public Task<IActionResult> BindData(
        string? keyword,
        string? productCodeUserName,
        string? productGrpCode,
        string? types,
        string? flagActive,
        string? attrCode,
        string? attrValue,
        int page = 0,
        int pageSize = 10)
        => Index(keyword, productCodeUserName, productGrpCode, types, flagActive, attrCode, attrValue, page, pageSize);

    // ── Màn 1 Wave 2: ProductInformation.cshtml ──────────────────────
    [HttpGet]
    public async Task<IActionResult> ProductInformation()
    {
        ViewBag.Lookups = await svc.GetLookupsAsync();
        return View("ProductInformation");
    }

    [HttpGet]
    public Task<IActionResult> Create() => ProductInformation();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductInformation(ProductUpsertInput input,
        string[]? dynKeys, string[]? dynVals)
    {
        input.DynamicFields = MergeDynamicFields(dynKeys, dynVals, input.DynamicFields);
        input.Actor = "web";
        var res = await svc.CreateAsync(input);
        if (!res.Ok)
        {
            TempData["Error"] = res.Message;
            ViewBag.Lookups = await svc.GetLookupsAsync();
            ViewBag.PrevInput = input;
            ViewBag.RequiresSpecialCharConfirm = res.RequiresSpecialCharConfirm;
            return View("ProductInformation");
        }
        TempData["Success"] = res.Message;
        return RedirectToAction(nameof(ProductInformationUpdate), new { id = res.ProductId });
    }

    // ── Màn 2 Wave 2: ProductInformation_Update.cshtml ───────────────
    [HttpGet]
    public async Task<IActionResult> ProductInformationUpdate(int id)
    {
        var vm = await svc.GetDetailAsync(id);
        if (vm == null) return NotFound();
        ViewBag.Lookups = await svc.GetLookupsAsync();
        return View("ProductInformation_Update", vm);
    }

    [HttpGet]
    public Task<IActionResult> Edit(int id) => ProductInformationUpdate(id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductInformationUpdate(int id, ProductUpsertInput input,
        string[]? dynKeys, string[]? dynVals)
    {
        // MVC form: khởi tạo collection rỗng nếu người dùng xóa sạch dòng cuối cùng
        input.Images ??= [];
        input.Files ??= [];
        input.Attributes ??= [];
        input.Units ??= [];
        input.DynamicFields = MergeDynamicFields(dynKeys, dynVals, input.DynamicFields);
        input.Actor = "web";
        var res = await svc.UpdateAsync(id, input);
        TempData[res.Ok ? "Success" : "Error"] = res.Message;
        if (!res.Ok && res.RequiresSpecialCharConfirm)
            TempData["WarnSpecialChar"] = "1";
        return RedirectToAction(nameof(ProductInformationUpdate), new { id });
    }

    // ── Thao tác hàng loạt trên BindDataMst_Product ──────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StopProducts(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveProductsAsync(ids, active: false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveProducts(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveProductsAsync(ids, active: true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProducts(List<int> ids)
    {
        var (ok, msg, _) = await svc.DeleteProductsAsync(ids);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnit(int unitId, int parentId)
    {
        var (ok, msg) = await svc.DeleteUnitAsync(unitId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ProductInformationUpdate), new { id = parentId });
    }

    [HttpGet]
    public async Task<IActionResult> Export(string? keyword, string? productGrpCode, string? types, string? flagActive, string? attrCode, string? attrValue)
    {
        var filter = BuildFilter(keyword, productGrpCode, types, flagActive, attrCode, attrValue, 0, 200);
        var bytes = await svc.ExportCsvAsync(filter);
        return File(bytes, "text/csv; charset=utf-8", $"DanhSachHangHoa-{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpGet]
    public IActionResult ExportTemplate()
    {
        var bytes = svc.ExportTemplateCsv();
        return File(bytes, "text/csv; charset=utf-8", "Template-Mst_Product.csv");
    }

    // ── Inline popup endpoints (ProductInformation & Update) ─────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGroup(string productGrpName, string? productGrpCodeParent)
    {
        var (ok, msg, data) = await svc.CreateGroupAsync(productGrpName, productGrpCodeParent);
        return ok ? Json(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBrand(string brandName)
    {
        var (ok, msg, data) = await svc.CreateBrandAsync(brandName);
        return ok ? Json(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAttribute(string attributeName)
    {
        var (ok, msg, data) = await svc.CreateAttributeAsync(attributeName);
        return ok ? Json(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAttribute(string attributeCode, string attributeName)
    {
        var (ok, msg, data) = await svc.UpdateAttributeAsync(attributeCode, attributeName);
        return ok ? Json(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDynamicField(string? code, string title, int controlType = 1, int dataType = 1)
    {
        var (ok, msg, data) = await svc.CreateDynamicFieldAsync(code, title, controlType, dataType);
        return ok ? Json(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDynamicField(string code, string title, int controlType = 1, int dataType = 1)
    {
        var (ok, msg, data) = await svc.UpdateDynamicFieldAsync(code, title, controlType, dataType);
        return ok ? Json(new { ok, msg, data }) : BadRequest(new { ok, error = msg });
    }

    // ── Màn 10 Wave 5: Mst_Product/ProductIngredient.cshtml (Prd_BOM) ─
    [HttpGet("/Product/ProductIngredient/{id:int?}")]
    [HttpGet("/Mst_Product/ProductIngredient/{id:int?}")]
    public async Task<IActionResult> ProductIngredient(int? id)
    {
        int targetId = id ?? 0;
        if (targetId <= 0)
        {
            var all = await svc.SearchAsync(new ProductSearchFilter { Page = 0, PageSize = 50 });
            var preferred = all.Items.FirstOrDefault(r => string.Equals(r.Product.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase))
                ?? all.Items.FirstOrDefault();
            if (preferred == null) return NotFound();
            targetId = preferred.Product.Id;
        }
        var vm = await svc.GetBomAsync(targetId);
        if (vm == null) return NotFound();
        ViewBag.Lookups = await svc.GetLookupsAsync();
        ViewBag.CandidateProducts = await svc.SearchBomComponentsAsync(targetId, null);
        ViewBag.AllParents = (await svc.SearchAsync(new ProductSearchFilter { Page = 0, PageSize = 100 })).Items.Select(x => x.Product).ToList();
        return View("ProductIngredient", vm);
    }

    [HttpPost("/Product/ProductIngredient/{id:int}")]
    [HttpPost("/Mst_Product/ProductIngredient/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProductIngredient(int id, List<ProductBomItemInput>? items)
    {
        var (ok, msg, _) = await svc.SaveBomAsync(id, items ?? [], "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ProductIngredient), new { id });
    }

    [HttpGet("/Product/SearchBomComponents")]
    public async Task<IActionResult> SearchBomComponents(int excludeId, string? keyword, string? productGrpCode, string? types)
    {
        var rows = await svc.SearchBomComponentsAsync(excludeId, keyword, productGrpCode, types);
        return Json(rows.Select(p => new
        {
            p.Id, p.ProductCode, p.ProductCodeUser, p.ProductName, p.ProductType,
            p.ProductGrpCode, p.BrandCode, p.UnitCode, p.UPBuy, p.UPSell, p.FlagBuy, p.FlagSell
        }));
    }

    private static ProductSearchFilter BuildFilter(
        string? keyword, string? productGrpCode, string? types, string? flagActive,
        string? attrCode, string? attrValue, int page, int pageSize)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        List<string>? typeList = string.IsNullOrWhiteSpace(types)
            ? null
            : types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        Dictionary<string, string>? attrDict = null;
        if (!string.IsNullOrWhiteSpace(attrCode) && !string.IsNullOrWhiteSpace(attrValue))
            attrDict = new() { [attrCode.Trim()] = attrValue.Trim() };

        return new ProductSearchFilter
        {
            Keyword = keyword,
            ProductGrpCode = productGrpCode,
            ProductTypes = typeList,
            FlagActive = active,
            AttributeFilters = attrDict,
            Page = page,
            PageSize = pageSize
        };
    }

    private static Dictionary<string, string> MergeDynamicFields(string[]? keys, string[]? vals, Dictionary<string, string>? existing)
    {
        var dict = existing != null ? new Dictionary<string, string>(existing) : new Dictionary<string, string>();
        if (keys == null || vals == null) return dict;
        for (int i = 0; i < Math.Min(keys.Length, vals.Length); i++)
        {
            var k = (keys[i] ?? "").Trim();
            var v = (vals[i] ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(k) && !string.IsNullOrWhiteSpace(v))
                dict[k] = v;
        }
        return dict;
    }
}
