using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Quản lý Lịch thu cước định kỳ theo Hợp đồng &amp; Tự động xuất Hóa đơn ĐT TT78.
/// Hỗ trợ cả route chuẩn /api/v1/subscriptions và /api/v1/recurring-schedules.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/subscriptions")]
[Route("api/v1/recurring-schedules")]
[Produces("application/json")]
public sealed class SubscriptionsController(ISubscriptionBillingService svc) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status = null,
        [FromQuery] string? cycle = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
        => Ok(await svc.ListAsync(status, cycle, q, page, pageSize, ct));

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateSubscriptionRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await svc.CreateAsync(req, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Created($"/api/v1/subscriptions/{data.Id}", new { ok = true, msg, data });
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateSubscriptionRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await svc.UpdateAsync(id, req, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpPost("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(
        long id,
        [FromBody] UpdateSubscriptionStatusRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await svc.UpdateStatusAsync(id, req?.Status ?? "", ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpPost("{id:long}/pause")]
    public async Task<IActionResult> Pause(long id, CancellationToken ct = default)
    {
        var (ok, msg, data) = await svc.UpdateStatusAsync(id, "Paused", ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpPost("{id:long}/resume")]
    public async Task<IActionResult> Resume(long id, CancellationToken ct = default)
    {
        var (ok, msg, data) = await svc.UpdateStatusAsync(id, "Active", ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpPost("run-due")]
    public async Task<IActionResult> RunDue(CancellationToken ct = default)
    {
        var result = await svc.RunDueCyclesAsync(null, ct);
        return Ok(new
        {
            ok = true,
            msg = result.IssuedCount > 0
                ? $"Đã phát hành {result.IssuedCount} Hóa đơn ĐT cho các kỳ cước đến hạn."
                : "Không có kỳ cước mới cần phát hành (đã xử lý hết hoặc bỏ qua trùng kỳ).",
            result
        });
    }

    [HttpPost("{id:long}/generate-run")]
    public async Task<IActionResult> GenerateRun(long id, CancellationToken ct = default)
    {
        var (ok, msg, data) = await svc.GenerateRecurringRunAsync(id, null, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpGet("runs")]
    public async Task<IActionResult> Runs(
        [FromQuery] long? subscriptionId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await svc.ListRunsAsync(subscriptionId, page, pageSize, ct));
}
