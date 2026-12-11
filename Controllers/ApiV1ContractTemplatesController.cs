using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API Thư viện Mẫu Hợp đồng Dịch vụ Điện tử (.pdf / .docx) &amp; Import Các bên ký từ Excel (.xlsx).
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/contract-templates")]
public sealed class ApiV1ContractTemplatesController(IContractTemplateService svc) : ControllerBase
{
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("catalog")]
    [Produces("application/json")]
    public async Task<IActionResult> Catalog() => Ok(await svc.GetCatalogAsync());

    [HttpGet("hddv-standard/{contractId:int}.{format}")]
    public async Task<IActionResult> ExportStandard(int contractId, string format, [FromQuery] string? inline = null)
        => await ExportTemplate("hddv-standard", contractId, format, IsInlineParam(inline));

    [HttpGet("hddv-enterprise/{contractId:int}.{format}")]
    public async Task<IActionResult> ExportEnterprise(int contractId, string format, [FromQuery] string? inline = null)
        => await ExportTemplate("hddv-enterprise", contractId, format, IsInlineParam(inline));

    private static bool IsInlineParam(string? v) =>
        string.Equals(v, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "1", StringComparison.Ordinal);

    [HttpGet("party-import-template.xlsx")]
    [Produces(XlsxContentType)]
    public async Task<IActionResult> PartyImportTemplate()
    {
        var bytes = await svc.BuildPartyImportTemplateExcelAsync();
        return File(bytes, XlsxContentType, $"Contract_Party_Template_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpPost("party-import")]
    [Produces("application/json")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportPartiesFile([FromForm] IFormFile? file, [FromForm] string? defaultContractCode)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "Vui lòng chọn tệp Excel (.xlsx) hợp lệ." });

        await using var stream = file.OpenReadStream();
        var result = await svc.ImportPartiesFromExcelAsync(stream, defaultContractCode);
        return Ok(new
        {
            ok = true,
            result.ImportedCount,
            result.UpdatedCount,
            result.SkippedCount,
            result.Messages,
            result.ImportedRows,
            msg = $"Đã nhập {result.ImportedCount} bên mới, cập nhật {result.UpdatedCount} bên (bỏ qua {result.SkippedCount})."
        });
    }

    [HttpPost("party-import/rows")]
    [Produces("application/json")]
    public async Task<IActionResult> ImportPartiesRows([FromBody] PartyImportBatchRequest req)
    {
        if (req.Rows == null || req.Rows.Count == 0)
            return BadRequest(new { error = "Danh sách dòng import không được rỗng." });

        var result = await svc.ImportPartiesFromRowsAsync(req.Rows, req.DefaultContractCode);
        return Ok(new
        {
            ok = true,
            result.ImportedCount,
            result.UpdatedCount,
            result.SkippedCount,
            result.Messages,
            result.ImportedRows,
            msg = $"Đã nhập {result.ImportedCount} bên mới, cập nhật {result.UpdatedCount} bên (bỏ qua {result.SkippedCount})."
        });
    }

    private async Task<IActionResult> ExportTemplate(string kind, int contractId, string format, bool inline = false)
    {
        var fmt = (format ?? "").Trim().ToLowerInvariant();
        if (fmt != "pdf" && fmt != "docx")
            return BadRequest(new { error = "Định dạng phải là pdf hoặc docx." });

        var bytes = await svc.RenderServiceContractAsync(kind, contractId, fmt);
        if (bytes == null)
            return NotFound(new { error = $"Không tìm thấy hợp đồng #{contractId} để xuất mẫu {kind}." });

        var contentType = fmt == "docx" ? DocxContentType : "application/pdf";
        var prefix = kind == "hddv-enterprise" ? "HopDongDV-Enterprise" : "HopDongDV-Standard";
        var fileName = $"{prefix}-{contractId}.{fmt}";
        if (inline && fmt == "pdf")
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
            return File(bytes, contentType);
        }
        return File(bytes, contentType, fileName);
    }
}

public sealed class PartyImportBatchRequest
{
    public string? DefaultContractCode { get; set; }
    public List<PartyImportRowInput> Rows { get; set; } = [];
}
