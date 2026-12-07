using Microsoft.AspNetCore.Mvc;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// API xuất báo cáo Hợp đồng điện tử ra Excel (.xlsx) và PDF (.pdf).
/// </summary>
[ApiController]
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
        [FromQuery] bool needToSign = false)
    {
        var bytes = await exportSvc.ExportContractsPdfAsync(BuildFilter(
            status, q, contractNo, contractCode, signBy, typeId, sendStatus, fromDate, toDate, needToSign));
        return File(
            bytes,
            "application/pdf",
            $"BaoCaoHopDong-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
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
