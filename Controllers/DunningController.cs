using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Quản lý Lịch nhắc nợ tự động (Cadence +3/+7/+14/+30d), Tính phí chậm trả &amp; Tạm dừng nhắc nợ theo Hợp đồng/Hóa đơn.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public sealed class DunningController(IDunningService dunningSvc) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("email")?.Value ?? "finance-ops";

    [HttpGet("dunning/schedules")]
    public async Task<IActionResult> ListSchedules(
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
        => Ok(await dunningSvc.ListSchedulesAsync(q, isActive, page, pageSize, ct));

    [HttpPost("dunning/schedules")]
    public async Task<IActionResult> CreateSchedule(
        [FromBody] UpsertDunningScheduleRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await dunningSvc.CreateScheduleAsync(req, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Created($"/api/v1/dunning/schedules/{data.Id}", new { ok = true, msg, data });
    }

    [HttpPut("dunning/schedules/{id:long}")]
    public async Task<IActionResult> UpdateSchedule(
        long id,
        [FromBody] UpsertDunningScheduleRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await dunningSvc.UpdateScheduleAsync(id, req, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpGet("dunning/overdue")]
    public async Task<IActionResult> ListOverdue(
        [FromQuery] DateTime? asOfUtc = null,
        CancellationToken ct = default)
        => Ok(new { items = await dunningSvc.GetOverdueTargetsAsync(asOfUtc, ct) });

    [HttpPost("dunning/run-preview")]
    public async Task<IActionResult> RunPreview(
        [FromBody] RunDunningPreviewRequest? req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await dunningSvc.RunPreviewAsync(req ?? new RunDunningPreviewRequest(), Actor(), ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, result = data });
    }

    [HttpPost("contracts/{id:long}/dunning/pause")]
    public async Task<IActionResult> PauseContractDunning(
        long id,
        [FromBody] PauseDunningRequest? req = null,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await dunningSvc.PauseDunningAsync("CONTRACT", id, req, Actor(), ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpPost("invoices/{id:long}/dunning/pause")]
    public async Task<IActionResult> PauseInvoiceDunning(
        long id,
        [FromBody] PauseDunningRequest? req = null,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await dunningSvc.PauseDunningAsync("INVOICE", id, req, Actor(), ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpGet("dunning/logs")]
    public async Task<IActionResult> ListLogs(
        [FromQuery] string? targetType = null,
        [FromQuery] long? targetId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await dunningSvc.ListLogsAsync(targetType, targetId, status, q, page, pageSize, ct));
}
