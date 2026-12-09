using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Bộ điều khiển API v1 mỏng (SOLID) phục vụ 14 màn hình Enterprise Closure, Kho tài liệu CKFinder,
/// Kiểm thử &amp; giám sát tiến trình ký số, và Phân tích điều hành cho Dashboard Thương mại.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public sealed class ApiV1EnterpriseClosureController(IEnterpriseClosureService svc) : ControllerBase
{
    /// <summary>
    /// Tổng hợp dữ liệu phân tích điều hành (theo loại HĐ, theo tháng, theo trạng thái, hộp thư chờ ký).
    /// </summary>
    [HttpGet("dashboard/analytics")]
    public async Task<IActionResult> DashboardAnalytics()
        => Ok(await svc.GetExecutiveAnalyticsAsync());

    /// <summary>
    /// Truy vấn ảnh chụp trạng thái sức khỏe nhanh của hệ thống (port 1:1 Igoss Home/s.cshtml).
    /// </summary>
    [HttpGet("system/health-snapshot")]
    public async Task<IActionResult> SystemHealthSnapshot()
        => Ok(await svc.GetSystemHealthSnapshotAsync());

    /// <summary>
    /// Liệt kê tài liệu trong Kho CKFinder có lọc thư mục, loại liên kết và từ khóa.
    /// </summary>
    [HttpGet("documents")]
    public async Task<IActionResult> Documents(
        [FromQuery] string? q,
        [FromQuery] string? folder,
        [FromQuery] string? refType,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 20)
    {
        var paged = await svc.SearchDocumentsAsync(new DocumentAssetFilter
        {
            Keyword = q,
            FolderPath = folder,
            RefType = refType,
            Page = page,
            PageSize = pageSize
        });
        var folders = await svc.GetDocumentFoldersAsync();
        return Ok(new
        {
            paged.Page,
            paged.PageSize,
            paged.TotalCount,
            paged.TotalPages,
            folders = folders.Select(f => new { folderPath = f.FolderPath, count = f.Count }),
            items = paged.Items.Select(x => new
            {
                x.Id,
                x.AssetCode,
                x.FolderPath,
                x.FileName,
                x.FileUrl,
                x.MimeType,
                x.SizeBytes,
                x.RefContractCode,
                x.RefType,
                x.Description,
                x.FlagPublic,
                x.FlagActive,
                x.CreateBy,
                x.CreatedAt,
                x.LUBy,
                x.UpdatedAt
            })
        });
    }

    /// <summary>
    /// Điểm nối CKFinder Connector tương thích tham số lệnh GetFolders / GetFiles / QuickUpload.
    /// </summary>
    [HttpGet("documents/connector")]
    public async Task<IActionResult> Connector([FromQuery] string? command = "GetFiles", [FromQuery] string? currentFolder = "/")
    {
        var folders = await svc.GetDocumentFoldersAsync();
        var files = await svc.SearchDocumentsAsync(new DocumentAssetFilter { FolderPath = currentFolder, Page = 0, PageSize = 50 });
        return Ok(new
        {
            command,
            currentFolder = string.IsNullOrWhiteSpace(currentFolder) ? "/" : currentFolder,
            folders = folders.Select(f => new { name = f.FolderPath, count = f.Count }),
            files = files.Items.Select(f => new
            {
                f.Id,
                f.AssetCode,
                f.FileName,
                f.FileUrl,
                f.MimeType,
                sizeKb = Math.Max(1, f.SizeBytes / 1024),
                f.RefContractCode,
                f.RefType,
                f.Description,
                f.CreatedAt
            })
        });
    }

    /// <summary>
    /// Thêm mới tài liệu vào Kho tài liệu CKFinder.
    /// </summary>
    [HttpPost("documents")]
    public async Task<IActionResult> CreateDocument([FromBody] DocumentAssetInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await svc.UpsertDocumentAsync(null, input);
        if (!ok || data == null) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, data });
    }

    /// <summary>
    /// Cập nhật thông tin tài liệu trong Kho tài liệu CKFinder.
    /// </summary>
    [HttpPut("documents/{id:int}")]
    public async Task<IActionResult> UpdateDocument(int id, [FromBody] DocumentAssetInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await svc.UpsertDocumentAsync(id, input);
        if (!ok || data == null) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, data });
    }

    /// <summary>
    /// Xóa tài liệu khỏi Kho tài liệu CKFinder.
    /// </summary>
    [HttpDelete("documents/{id:int}")]
    public async Task<IActionResult> DeleteDocument(int id)
    {
        var (ok, msg) = await svc.DeleteDocumentAsync(id);
        return ok ? Ok(new { ok, msg }) : NotFound(new { ok, error = msg });
    }

    /// <summary>
    /// Liệt kê các phiên xử lý ký số (port 1:1 ESign FrmProsessing.cs).
    /// </summary>
    [HttpGet("esign/processing-jobs")]
    public async Task<IActionResult> ListProcessingJobs([FromQuery] string? contractCode = null)
    {
        var items = await svc.ListProcessingJobsAsync(contractCode);
        return Ok(new { totalCount = items.Count, items });
    }

    /// <summary>
    /// Khởi tạo phiên xử lý ký số mới (FrmProsessing).
    /// </summary>
    [HttpPost("esign/processing-jobs")]
    public async Task<IActionResult> CreateProcessingJob([FromBody] ESignProcessingJobInput input)
    {
        var (ok, msg, data) = await svc.UpsertProcessingJobAsync(null, input);
        if (!ok || data == null) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, data });
    }

    /// <summary>
    /// Cập nhật phần trăm tiến độ phiên xử lý ký số (FrmProsessing.getValue).
    /// </summary>
    [HttpPut("esign/processing-jobs/{id:int}")]
    public async Task<IActionResult> UpdateProcessingJob(int id, [FromBody] ESignProcessingJobInput input)
    {
        var (ok, msg, data) = await svc.UpsertProcessingJobAsync(id, input);
        if (!ok || data == null) return BadRequest(new { ok, error = msg });
        return Ok(new { ok, msg, data });
    }

    /// <summary>
    /// Lấy lịch sử kiểm thử ký số &amp; chứng thư số (SignTest).
    /// </summary>
    [HttpGet("esign/diagnostics")]
    public async Task<IActionResult> ListDiagnostics([FromQuery] int take = 30)
    {
        var items = await svc.ListDiagnosticLogsAsync(take);
        return Ok(new { totalCount = items.Count, items });
    }

    /// <summary>
    /// Chạy kiểm thử ký số USB Token / Server HSM / Remote CA (SignTest &amp; SignScripts_bk).
    /// </summary>
    [HttpPost("esign/test-sign")]
    public async Task<IActionResult> RunDiagnostic([FromBody] ESignDiagnosticInput input)
    {
        input.Actor = "api";
        var (ok, msg, data) = await svc.RunDiagnosticTestAsync(input);
        return Ok(new { ok, msg, data });
    }
}
