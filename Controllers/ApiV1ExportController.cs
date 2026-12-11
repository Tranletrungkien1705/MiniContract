using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API xuất báo cáo Hợp đồng điện tử ra Excel (.xlsx) và PDF (.pdf).
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/export")]
public sealed class ApiV1ExportController(IContractExportService exportSvc) : ControllerBase
{
    /// <summary>
    /// Xuất danh sách Hợp đồng điện tử, Bên ký, Trạng thái ký &amp; Audit log ra Excel (.xlsx).
    /// </summary>
    [HttpGet("contracts.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportContractsExcel(
        [FromQuery] ContractStatus? status,
        [FromQuery] string? q,
        [FromQuery] string? contractNo,
        [FromQuery] string? contractCode,
        [FromQuery] string? signBy,
        [FromQuery] int? typeId,
        [FromQuery] string? sendStatus,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] bool needToSign = false)
    {
        var bytes = await exportSvc.ExportContractsExcelAsync(BuildFilter(
            status, q, contractNo, contractCode, signBy, typeId, sendStatus, fromDate, toDate, needToSign));
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"BaoCaoHopDong-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    /// <summary>
    /// Xuất Báo cáo Tổng hợp Hợp đồng Điện tử ra PDF (.pdf).
    /// </summary>
    [HttpGet("contracts.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportContractsPdf(
        [FromQuery] ContractStatus? status,
        [FromQuery] string? q,
        [FromQuery] string? contractNo,
        [FromQuery] string? contractCode,
        [FromQuery] string? signBy,
        [FromQuery] int? typeId,
        [FromQuery] string? sendStatus,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] bool needToSign = false,
        [FromQuery] string? inline = null)
    {
        var bytes = await exportSvc.ExportContractsPdfAsync(BuildFilter(
            status, q, contractNo, contractCode, signBy, typeId, sendStatus, fromDate, toDate, needToSign));
        return PdfResult(bytes, $"BaoCaoHopDong-{DateTime.Now:yyyyMMdd-HHmm}.pdf", IsInlineParam(inline));
    }

    /// <summary>
    /// Xuất bảng dữ liệu Master hoặc màn hình 1:1 bất kỳ ra Excel (.xlsx).
    /// </summary>
    [HttpPost("table.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public IActionResult ExportTableExcel([FromBody] TableExportRequest req)
    {
        var bytes = exportSvc.ExportTableExcel(req ?? new TableExportRequest());
        var baseName = string.IsNullOrWhiteSpace(req?.FileName) ? "DanhMucMaster" : req!.FileName!.Trim();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{baseName}-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    /// <summary>
    /// Xuất bảng dữ liệu Master hoặc màn hình 1:1 bất kỳ ra PDF (.pdf).
    /// </summary>
    [HttpPost("table.pdf")]
    [Produces("application/pdf")]
    public IActionResult ExportTablePdf([FromBody] TableExportRequest req)
    {
        var bytes = exportSvc.ExportTablePdf(req ?? new TableExportRequest());
        var baseName = string.IsNullOrWhiteSpace(req?.FileName) ? "DanhMucMaster" : req!.FileName!.Trim();
        return File(
            bytes,
            "application/pdf",
            $"{baseName}-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    /// <summary>
    /// Xuất PDF hồ sơ 1 Hợp đồng điện tử (hỗ trợ cả /api/v1/export/contracts/{id}/pdf và /Contract/Pdf/{id}).
    /// </summary>
    [HttpGet("contracts/{id:int}/pdf")]
    [HttpGet("/Contract/Pdf/{id:int}")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportSingleContractPdf(int id, [FromQuery] string? inline = null)
    {
        var bytes = await exportSvc.ExportSingleContractPdfAsync(id);
        if (bytes == null) return NotFound(new { error = "Không tìm thấy hợp đồng." });
        return PdfResult(bytes, $"HopDong-{id}-{DateTime.Now:yyyyMMdd}.pdf", IsInlineParam(inline));
    }

    private static bool IsInlineParam(string? v) =>
        string.Equals(v, "true", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "1", StringComparison.Ordinal);

    private IActionResult PdfResult(byte[] bytes, string fileName, bool inline)
    {
        if (inline)
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
            return File(bytes, "application/pdf");
        }
        return File(bytes, "application/pdf", fileName);
    }

    /// <summary>
    /// Xuất Báo cáo Quản trị Pro (Gia hạn 30/60/90d, Ký lô, Điều khoản) ra Excel (.xlsx).
    /// </summary>
    [HttpGet("governance-bi.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportGovernanceBiExcel()
    {
        var bytes = await exportSvc.ExportGovernanceBiExcelAsync();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"QuanTriHopDongBI-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    /// <summary>
    /// Xuất Báo cáo Quản trị Pro (Gia hạn 30/60/90d, Ký lô, Điều khoản) ra PDF (.pdf).
    /// </summary>
    [HttpGet("governance-bi.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportGovernanceBiPdf()
    {
        var bytes = await exportSvc.ExportGovernanceBiPdfAsync();
        return File(
            bytes,
            "application/pdf",
            $"QuanTriHopDongBI-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    private static ContractSearchFilter BuildFilter(
        ContractStatus? status,
        string? q,
        string? contractNo,
        string? contractCode,
        string? signBy,
        int? typeId,
        string? sendStatus,
        DateTime? fromDate,
        DateTime? toDate,
        bool needToSign) => new()
        {
            Status = status,
            Keyword = q,
            ContractNo = contractNo,
            ContractCode = contractCode,
            SignBy = signBy,
            TypeId = typeId,
            SendStatus = sendStatus,
            FromDate = fromDate,
            ToDate = toDate,
            NeedToSign = needToSign
        };
}
