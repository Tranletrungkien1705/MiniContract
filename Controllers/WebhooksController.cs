using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Quản lý Webhook Endpoint, chữ ký HMAC-SHA256, lịch sử giao nhận &amp; Dead Letter Queue (DLQ) Replay Inspector.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/webhooks")]
[Produces("application/json")]
public sealed class WebhooksController(IWebhookDlqService webhookSvc) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? User?.FindFirst("email")?.Value ?? "integration-ops";

    [HttpGet("endpoints")]
    public async Task<IActionResult> ListEndpoints(CancellationToken ct = default)
        => Ok(new { items = await webhookSvc.ListEndpointsAsync(ct) });

    [HttpPost("endpoints")]
    public async Task<IActionResult> CreateEndpoint(
        [FromBody] UpsertWebhookEndpointRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await webhookSvc.CreateEndpointAsync(req, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Created($"/api/v1/webhooks/endpoints/{data.Id}", new { ok = true, msg, data });
    }

    [HttpPut("endpoints/{id:long}")]
    public async Task<IActionResult> UpdateEndpoint(
        long id,
        [FromBody] UpsertWebhookEndpointRequest req,
        CancellationToken ct = default)
    {
        var (ok, msg, data) = await webhookSvc.UpdateEndpointAsync(id, req, ct);
        if (!ok || data is null)
            return BadRequest(new { ok = false, error = msg });

        return Ok(new { ok = true, msg, data });
    }

    [HttpGet("deliveries")]
    public async Task<IActionResult> ListDeliveries(
        [FromQuery] string? status = null,
        [FromQuery] string? eventType = null,
        [FromQuery] long? endpointId = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await webhookSvc.ListDeliveriesAsync(status, eventType, endpointId, q, page, pageSize, ct));

    [HttpGet("dlq")]
    public async Task<IActionResult> ListDlq(
        [FromQuery] string? status = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await webhookSvc.ListDlqAsync(status, q, page, pageSize, ct));

    [HttpPost("deliveries/{id:long}/replay")]
    public async Task<IActionResult> ReplayDelivery(
        long id,
        [FromBody] ReplayWebhookRequest? req = null,
        CancellationToken ct = default)
    {
        var res = await webhookSvc.ReplayWebhookAsync(id, Actor(), req, ct);
        if (res.Attempt is null && res.DlqItem is null)
            return NotFound(new { ok = false, error = res.Message });

        return Ok(new { ok = res.Ok, msg = res.Message, attempt = res.Attempt, dlqItem = res.DlqItem });
    }

    [HttpPost("dlq/replay-batch")]
    public async Task<IActionResult> ReplayBatch(
        [FromBody] ReplayDlqBatchRequest? req = null,
        CancellationToken ct = default)
    {
        var result = await webhookSvc.ReplayDlqBatchAsync(req ?? new ReplayDlqBatchRequest([]), Actor(), ct);
        return Ok(new
        {
            ok = result.FailedCount == 0,
            msg = $"Đã replay {result.ReplayedCount}/{result.TotalRequested} sự kiện DLQ thành công.",
            result
        });
    }

    [HttpPost("endpoints/{id:long}/test-ping")]
    public async Task<IActionResult> TestPing(
        long id,
        [FromBody] TestPingWebhookRequest? req = null,
        CancellationToken ct = default)
    {
        var res = await webhookSvc.TestPingEndpointAsync(id, req, Actor(), ct);
        if (res.Attempt is null)
            return NotFound(new { ok = false, error = res.Message });

        return Ok(new { ok = res.Ok, msg = res.Message, attempt = res.Attempt, dlqItem = res.DlqItem });
    }
}
