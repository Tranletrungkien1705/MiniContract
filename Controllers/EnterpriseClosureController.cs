using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Bộ điều khiển MVC cho 14 màn hình còn lại của 2020.6.QContract
/// (CKFinder, ESign Processing/SignTest/SignCopy, Modal/Scripts/Template 2022, TempContract UpdateCopy, Home/s).
/// </summary>
public sealed class EnterpriseClosureController(
    IEnterpriseClosureService closureSvc,
    IContractService contractSvc,
    ITempContractService tempSvc) : Controller
{
    /// <summary>Trình kết nối kho tài liệu CKFinder (connector.aspx).</summary>
    [HttpGet("/CKFinder/Connector")]
    public async Task<IActionResult> CKFinderConnector([FromQuery] string? folder = "/")
    {
        ViewBag.Folders = await closureSvc.GetDocumentFoldersAsync();
        ViewBag.Files = await closureSvc.SearchDocumentsAsync(new DocumentAssetFilter { FolderPath = folder, Page = 0, PageSize = 50 });
        ViewBag.CurrentFolder = folder ?? "/";
        return View("~/Views/CKFinder/Connector.cshtml");
    }

    /// <summary>Hộp thoại chọn 1 tệp từ CKFinder (popup.aspx).</summary>
    [HttpGet("/CKFinder/Popup")]
    public async Task<IActionResult> CKFinderPopup([FromQuery] string? folder = "/")
    {
        ViewBag.Files = await closureSvc.SearchDocumentsAsync(new DocumentAssetFilter { FolderPath = folder, Page = 0, PageSize = 50 });
        return View("~/Views/CKFinder/Popup.cshtml");
    }

    /// <summary>Hộp thoại chọn nhiều tệp gắn vào nhiều trường form (popups.aspx).</summary>
    [HttpGet("/CKFinder/Popups")]
    public async Task<IActionResult> CKFinderPopups([FromQuery] string? folder = "/")
    {
        ViewBag.Files = await closureSvc.SearchDocumentsAsync(new DocumentAssetFilter { FolderPath = folder, Page = 0, PageSize = 50 });
        return View("~/Views/CKFinder/Popups.cshtml");
    }

    /// <summary>Trình quản lý tài liệu độc lập CKFinder (standalone.aspx).</summary>
    [HttpGet("/CKFinder/Standalone")]
    public async Task<IActionResult> CKFinderStandalone([FromQuery] string? q = null, [FromQuery] string? folder = "/")
    {
        ViewBag.Folders = await closureSvc.GetDocumentFoldersAsync();
        ViewBag.Files = await closureSvc.SearchDocumentsAsync(new DocumentAssetFilter { Keyword = q, FolderPath = folder, Page = 0, PageSize = 50 });
        ViewBag.Keyword = q ?? "";
        ViewBag.CurrentFolder = folder ?? "/";
        return View("~/Views/CKFinder/Standalone.cshtml");
    }

    /// <summary>Trang kiểm tra trạng thái nhanh hệ thống (Igoss Home/s.cshtml).</summary>
    [HttpGet("/Home/s")]
    public async Task<IActionResult> SystemQuickStatus()
        => View("~/Views/Home/S.cshtml", await closureSvc.GetSystemHealthSnapshotAsync());

    /// <summary>Khung modal mở rộng hợp đồng phiên bản 20221102 (Contract_Contract/Modal_20221102.cshtml).</summary>
    [HttpGet("/Contract_Contract/Modal_20221102")]
    public async Task<IActionResult> ContractModal20221102(int? id = null)
    {
        var contracts = await contractSvc.SearchContractsPagedAsync(new ContractSearchFilter { Page = 0, PageSize = 10 });
        ViewBag.Contracts = contracts.Items;
        ViewBag.TargetId = id ?? contracts.Items.FirstOrDefault()?.Id;
        return View("~/Views/Contract/Modal_20221102.cshtml");
    }

    /// <summary>Khối template động các bên ký &amp; tài liệu tham chiếu (Contract_Contract/Template_20221102.cshtml).</summary>
    [HttpGet("/Contract_Contract/Template_20221102")]
    public IActionResult ContractTemplate20221102()
        => View("~/Views/Contract/Template_20221102.cshtml");

    /// <summary>Module kịch bản quản lý người ký &amp; AccessKey (Contract_Contract/Scripts_20221102.cshtml).</summary>
    [HttpGet("/Contract_Contract/Scripts_20221102")]
    public IActionResult ContractScripts20221102()
        => View("~/Views/Contract/Scripts_20221102.cshtml");

    /// <summary>Module kịch bản mẫu hợp đồng (Contract_TempContract/Scripts_20220111.cshtml).</summary>
    [HttpGet("/Contract_TempContract/Scripts_20220111")]
    public IActionResult TempContractScripts20220111()
        => View("~/Views/TempContract/Scripts_20220111.cshtml");

    /// <summary>Không gian ký hợp đồng PDF &amp; xem chi tiết chữ ký (Contract_Contract/Sign - Copy.cshtml).</summary>
    [HttpGet("/Contract_Contract/SignCopy")]
    [HttpGet("/Contract_Contract/Sign - Copy")]
    public async Task<IActionResult> ContractSignCopy(int? id = null)
    {
        var list = await contractSvc.SearchContractsPagedAsync(new ContractSearchFilter { Page = 0, PageSize = 5 });
        var target = id.HasValue ? await contractSvc.GetAsync(id.Value) : list.Items.FirstOrDefault();
        return View("~/Views/Contract/SignCopy.cshtml", target);
    }

    /// <summary>Cầu nối script ký số Client/Server/Remote (Contract_Contract/SignScripts_bk.cshtml).</summary>
    [HttpGet("/Contract_Contract/SignScripts_bk")]
    public IActionResult ContractSignScriptsBk()
        => View("~/Views/Contract/SignScripts_bk.cshtml");

    /// <summary>Bàn kiểm thử ký số &amp; chứng thư số (Contract_Contract/SignTest.cshtml).</summary>
    [HttpGet("/Contract_Contract/SignTest")]
    public async Task<IActionResult> ContractSignTest()
    {
        ViewBag.Logs = await closureSvc.ListDiagnosticLogsAsync(20);
        return View("~/Views/Contract/SignTest.cshtml");
    }

    /// <summary>Trình chỉnh sửa mẫu hợp đồng đa bên &amp; tọa độ ký (Contract_TempContract/Update - Copy.cshtml).</summary>
    [HttpGet("/Contract_TempContract/UpdateCopy")]
    [HttpGet("/Contract_TempContract/Update - Copy")]
    public async Task<IActionResult> TempContractUpdateCopy(int? id = null)
    {
        var paged = await tempSvc.SearchAsync(new TempContractSearchFilter { Page = 0, PageSize = 10 });
        var model = id.HasValue ? await tempSvc.GetAsync(id.Value) : paged.Items.FirstOrDefault();
        return View("~/Views/TempContract/UpdateCopy.cshtml", model);
    }

    /// <summary>Màn hình giám sát tiến trình ký số (ESign/idn.ESign.Application/FrmProsessing.cs).</summary>
    [HttpGet("/ESign/Processing")]
    public async Task<IActionResult> ESignProcessing()
    {
        var jobs = await closureSvc.ListProcessingJobsAsync();
        return View("~/Views/ESign/Processing.cshtml", jobs);
    }
}
