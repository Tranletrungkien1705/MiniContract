using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>Quản lý danh mục Loại hợp đồng (port 1:1 Mst_ContractType/Index.cshtml — Mst_ContractType).</summary>
public class ContractTypeController(IContractTypeService svc) : Controller
{
    [HttpGet("/ContractType")]
    [HttpGet("/ContractType/Index")]
    [HttpGet("/Mst_ContractType")]
    [HttpGet("/Mst_ContractType/Index")]
    public async Task<IActionResult> Index(
        string? keyword,
        string? flagActive,
        string? flagGenContractNo,
        int page = 0,
        int pageSize = 15)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        bool? genNo = flagGenContractNo switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new ContractTypeSearchFilter
        {
            Keyword = keyword,
            FlagActive = active,
            FlagGenContractNo = genNo,
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.FlagGenRaw = flagGenContractNo ?? "";
        return View("Index", await svc.SearchAsync(filter));
    }

    // port 1:1 Mst_ContractType/BindDataMst_ContractType.cshtml
    [HttpGet("/ContractType/BindDataMst_ContractType")]
    [HttpGet("/Mst_ContractType/BindDataMst_ContractType")]
    public async Task<IActionResult> BindDataMst_ContractType(
        string? keyword,
        string? flagActive,
        string? flagGenContractNo,
        int page = 0,
        int pageSize = 15,
        bool partial = false)
    {
        bool? active = flagActive switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        bool? genNo = flagGenContractNo switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        };
        var filter = new ContractTypeSearchFilter
        {
            Keyword = keyword,
            FlagActive = active,
            FlagGenContractNo = genNo,
            Page = page,
            PageSize = pageSize
        };
        ViewBag.Filter = filter;
        ViewBag.FlagActiveRaw = flagActive ?? "";
        ViewBag.FlagGenRaw = flagGenContractNo ?? "";
        ViewBag.IsPartial = partial;
        var res = await svc.SearchAsync(filter);
        return partial ? PartialView("BindDataMst_ContractType", res) : View("BindDataMst_ContractType", res);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContractTypeUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.CreateAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, ContractTypeUpsertInput input)
    {
        input.Actor = "web";
        var (ok, msg, _) = await svc.UpdateAsync(id, input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, msg) = await svc.DeleteAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMulti(List<int> ids)
    {
        var (ok, msg, _) = await svc.DeleteMultiAsync(ids ?? []);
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
        var rows = new List<ContractTypeUpsertInput>();
        await reader.ReadLineAsync();
        while (await reader.ReadLineAsync() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = line.Split(',');
            if (cols.Length < 2) continue;
            bool gen = cols.ElementAtOrDefault(3)?.Trim('"', ' ') is "1" or "true";
            int? seqLen = int.TryParse(cols.ElementAtOrDefault(6)?.Trim('"', ' '), out var sl) ? sl : null;
            bool active = (cols.ElementAtOrDefault(7)?.Trim('"', ' ') ?? "1") is "1" or "true";
            rows.Add(new ContractTypeUpsertInput
            {
                Code = cols.ElementAtOrDefault(0)?.Trim('"', ' '),
                Name = cols.ElementAtOrDefault(1)?.Trim('"', ' '),
                Description = cols.ElementAtOrDefault(2)?.Trim('"', ' '),
                FlagGenContractNo = gen,
                TypefixCode = cols.ElementAtOrDefault(4)?.Trim('"', ' '),
                TypefixInput = cols.ElementAtOrDefault(5)?.Trim('"', ' '),
                SeqNumberLength = seqLen,
                FlagActive = active,
                Actor = "import"
            });
        }
        var (ok, msg, _, _) = await svc.ImportRowsAsync(rows);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Export(string? keyword, string? flagActive, string? flagGenContractNo)
    {
        bool? active = flagActive switch { "1" or "true" => true, "0" or "false" => false, _ => null };
        bool? genNo = flagGenContractNo switch { "1" or "true" => true, "0" or "false" => false, _ => null };
        var bytes = await svc.ExportCsvAsync(new ContractTypeSearchFilter
        {
            Keyword = keyword,
            FlagActive = active,
            FlagGenContractNo = genNo
        });
        return File(bytes, "text/csv; charset=utf-8", $"DanhMucLoaiHopDong-{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpGet]
    public IActionResult ExportTemplate()
        => File(svc.ExportTemplateCsv(), "text/csv; charset=utf-8", "Template-Mst_ContractType.csv");

    [HttpGet]
    public async Task<IActionResult> SuggestContractNo(int typeId)
    {
        var ct = await svc.GetAsync(typeId);
        if (ct == null) return NotFound();
        var suggested = await svc.SuggestContractNoAsync(typeId);
        var channels = new List<string>();
        if (ct.FlagEmailContract) channels.Add("EMAIL");
        if (ct.FlagSMSContract) channels.Add("SMS");
        if (ct.FlagZaloContract) channels.Add("ZALO");
        var otpChannels = new List<string>();
        if (ct.FlagEmailOTP) otpChannels.Add("EMAIL");
        if (ct.FlagSMSOTP) otpChannels.Add("SMS");
        if (ct.FlagZaloOTP) otpChannels.Add("ZALO");
        return Json(new
        {
            ok = true,
            contractNo = suggested,
            flagGenContractNo = ct.FlagGenContractNo,
            bodyTemplate = ct.BodyTemplate,
            channelContract = channels,
            channelOtp = otpChannels
        });
    }
}
