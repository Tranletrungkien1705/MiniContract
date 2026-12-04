using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>Quản lý danh mục Khách hàng / Đối tác (port 1:1 Mst_Customer/Index.cshtml &amp; Create.cshtml — Mst_Customer).</summary>
public class CustomerController(ICustomerService svc, IUserService userSvc) : Controller
{
    [HttpGet("/Customer")]
    [HttpGet("/Customer/Index")]
    [HttpGet("/Mst_Customer")]
    [HttpGet("/Mst_Customer/Index")]
    public async Task<IActionResult> Index(
        string? keyword,
        string? customerGrpCode,
        string? customerType,
        string? customerSourceCode,
        string? mobilePhone,
        string? contactEmail,
        string? flagActive,
        bool flagDealer = false,
        bool flagSupplier = false,
        bool flagEndUser = false,
        bool flagShipper = false,
        bool flagBank = false,
        bool flagInsurrance = false,
        int page = 0,
        int pageSize = 15)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new CustomerSearchFilter
        {
            Keyword = keyword,
            CustomerGrpCode = customerGrpCode,
            CustomerType = customerType,
            CustomerSourceCode = customerSourceCode,
            MobilePhone = mobilePhone,
            ContactEmail = contactEmail,
            FlagActive = active,
            FlagDealer = flagDealer,
            FlagSupplier = flagSupplier,
            FlagEndUser = flagEndUser,
            FlagShipper = flagShipper,
            FlagBank = flagBank,
            FlagInsurrance = flagInsurrance,
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.Lookups = await svc.GetLookupsAsync();
        return View("Index", await svc.SearchAsync(filter));
    }

    [HttpGet("/Customer/Create")]
    [HttpGet("/Mst_Customer/Create")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Lookups = await svc.GetLookupsAsync();
        ViewBag.Users = (await userSvc.SearchAsync(new UserSearchFilter { PageSize = 100 })).Items;
        return View("Create", new CustomerUpsertInput { FlagActive = true, CustomerType = "DN", CustomerGender = "MALE" });
    }

    [HttpPost("/Customer/Create")]
    [HttpPost("/Mst_Customer/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerUpsertInput input, bool saveAndCreate = false, string? returnView = null)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok && string.Equals(returnView, "Create", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Lookups = await svc.GetLookupsAsync();
            ViewBag.Users = (await userSvc.SearchAsync(new UserSearchFilter { PageSize = 100 })).Items;
            return View("Create", input);
        }
        if (ok && saveAndCreate)
            return RedirectToAction(nameof(Create));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, CustomerUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCustomers(List<int> ids)
    {
        var (ok, msg, _) = await svc.DeleteAsync(ids ?? []);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StopCustomers(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveAsync(ids ?? [], false);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveCustomers(List<int> ids)
    {
        var (ok, msg, _) = await svc.SetActiveAsync(ids ?? [], true);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportCsv(IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn file CSV hợp lệ.";
            return RedirectToAction(nameof(Index));
        }
        using var reader = new StreamReader(file.OpenReadStream());
        var rows = new List<CustomerUpsertInput>();
        string? header = await reader.ReadLineAsync();
        while (await reader.ReadLineAsync() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = line.Split(',');
            if (cols.Length < 2) continue;
            rows.Add(new CustomerUpsertInput
            {
                CustomerCode = cols.ElementAtOrDefault(0)?.Trim('"', ' '),
                CustomerName = cols.ElementAtOrDefault(1)?.Trim('"', ' '),
                CustomerType = cols.ElementAtOrDefault(2)?.Trim('"', ' '),
                CustomerGrpCode = cols.ElementAtOrDefault(3)?.Trim('"', ' '),
                CustomerSourceCode = cols.ElementAtOrDefault(4)?.Trim('"', ' '),
                CustomerMobilePhone = cols.ElementAtOrDefault(5)?.Trim('"', ' '),
                ContactEmail = cols.ElementAtOrDefault(6)?.Trim('"', ' '),
                CustomerAddress = cols.ElementAtOrDefault(7)?.Trim('"', ' '),
                MST = cols.ElementAtOrDefault(8)?.Trim('"', ' '),
                RepresentName = cols.ElementAtOrDefault(9)?.Trim('"', ' '),
                Actor = "import"
            });
        }
        var (ok, msg, _, _) = await svc.ImportRowsAsync(rows);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        string? keyword,
        string? customerGrpCode,
        string? customerType,
        string? customerSourceCode,
        string? mobilePhone,
        string? contactEmail,
        string? flagActive,
        bool flagDealer = false,
        bool flagSupplier = false,
        bool flagEndUser = false,
        bool flagShipper = false,
        bool flagBank = false,
        bool flagInsurrance = false)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var bytes = await svc.ExportCsvAsync(new CustomerSearchFilter
        {
            Keyword = keyword,
            CustomerGrpCode = customerGrpCode,
            CustomerType = customerType,
            CustomerSourceCode = customerSourceCode,
            MobilePhone = mobilePhone,
            ContactEmail = contactEmail,
            FlagActive = active,
            FlagDealer = flagDealer,
            FlagSupplier = flagSupplier,
            FlagEndUser = flagEndUser,
            FlagShipper = flagShipper,
            FlagBank = flagBank,
            FlagInsurrance = flagInsurrance
        });
        return File(bytes, "text/csv; charset=utf-8", $"DanhSachKhachHang-{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpGet]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Template-Mst_Customer.csv");
}
