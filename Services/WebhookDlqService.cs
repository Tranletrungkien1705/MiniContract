using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using VinaCore.Core.Security;

namespace MiniContract.Services;

/// <summary>
/// Tạo và kiểm chứng chữ ký HMAC-SHA256 cho payload Webhook gửi đối tác.
/// </summary>
public static class HmacSignatureHelper
{
    public static string ComputeSignature(string secret, string payloadJson, string timestamp)
    {
        var keyBytes = Encoding.UTF8.GetBytes(secret ?? string.Empty);
        var messageBytes = Encoding.UTF8.GetBytes($"{timestamp}.{payloadJson ?? "{}"}");
        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(messageBytes);
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool VerifySignature(string secret, string payloadJson, string timestamp, string signature)
    {
        if (string.IsNullOrWhiteSpace(signature)) return false;
        var expected = ComputeSignature(secret, payloadJson, timestamp);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(signature.Trim()));
    }
}

public record UpsertWebhookEndpointRequest(
    string EndpointCode,
    string Name,
    string TargetUrl,
    string? SecretKey = null,
    string EventsCsv = "contract.signed,invoice.issued,dunning.overdue",
    bool IsActive = true,
    int TimeoutSeconds = 10,
    int MaxRetries = 3);

public record ReplayWebhookRequest(bool SimulateSuccess = false);

public record ReplayDlqBatchRequest(List<long> Ids, bool SimulateSuccess = false);

public record TestPingWebhookRequest(string? EventType = "webhook.ping", bool SimulateSuccess = false);

public record WebhookEndpointDto(
    long Id,
    string EndpointCode,
    string Name,
    string TargetUrl,
    string MaskedSecret,
    string EventsCsv,
    bool IsActive,
    int TimeoutSeconds,
    int MaxRetries,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public record WebhookSummaryDto(
    int TotalEndpoints,
    int ActiveEndpoints,
    int TotalDeliveries,
    int DeliveredCount,
    int FailedCount,
    int DlqPendingCount,
    int ReplayedCount,
    double AvgLatencyMs);

public record WebhookDeliveriesResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    WebhookSummaryDto Summary,
    List<WebhookDeliveryAttempt> Items);

public record WebhookDlqListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    List<WebhookDlq> Items);

public record ReplayWebhookResult(
    bool Ok,
    string Message,
    WebhookDeliveryAttempt? Attempt,
    WebhookDlq? DlqItem);

public record ReplayDlqBatchResult(
    int TotalRequested,
    int ReplayedCount,
    int FailedCount,
    List<ReplayWebhookResult> Items);

public interface IWebhookDlqService
{
    Task<List<WebhookEndpointDto>> ListEndpointsAsync(CancellationToken ct = default);
    Task<(bool Ok, string Message, WebhookEndpointDto? Data)> CreateEndpointAsync(UpsertWebhookEndpointRequest req, CancellationToken ct = default);
    Task<(bool Ok, string Message, WebhookEndpointDto? Data)> UpdateEndpointAsync(long id, UpsertWebhookEndpointRequest req, CancellationToken ct = default);
    Task<WebhookDeliveriesResponse> ListDeliveriesAsync(string? status = null, string? eventType = null, long? endpointId = null, string? q = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<WebhookDlqListResponse> ListDlqAsync(string? status = null, string? q = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<ReplayWebhookResult> ReplayWebhookAsync(long deliveryOrDlqId, string actor, ReplayWebhookRequest? req = null, CancellationToken ct = default);
    Task<ReplayDlqBatchResult> ReplayDlqBatchAsync(ReplayDlqBatchRequest req, string actor, CancellationToken ct = default);
    Task<ReplayWebhookResult> TestPingEndpointAsync(long endpointId, TestPingWebhookRequest? req, string actor, CancellationToken ct = default);
}

public sealed class WebhookDlqService(
    AppDbContext db,
    IHttpClientFactory httpFactory,
    IHostEnvironment env,
    ILogger<WebhookDlqService> logger) : IWebhookDlqService
{
    private static string MaskSecret(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret)) return "—";
        if (secret.Length <= 8) return "****";
        return secret[..6] + "••••" + secret[^4..];
    }

    private static WebhookEndpointDto ToDto(WebhookEndpoint e) => new(
        e.Id,
        e.EndpointCode,
        e.Name,
        e.TargetUrl,
        MaskSecret(e.SecretKey),
        e.EventsCsv,
        e.IsActive,
        e.TimeoutSeconds,
        e.MaxRetries,
        e.CreatedAtUtc,
        e.UpdatedAtUtc);

    public async Task<List<WebhookEndpointDto>> ListEndpointsAsync(CancellationToken ct = default)
    {
        var list = await db.WebhookEndpoints
            .AsNoTracking()
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<(bool Ok, string Message, WebhookEndpointDto? Data)> CreateEndpointAsync(
        UpsertWebhookEndpointRequest req,
        CancellationToken ct = default)
    {
        if (req is null)
            return (false, "Dữ liệu Webhook Endpoint không hợp lệ.", null);

        var code = (req.EndpointCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            return (false, "Vui lòng nhập Mã Endpoint (EndpointCode).", null);
        if (string.IsNullOrWhiteSpace(req.Name))
            return (false, "Vui lòng nhập Tên Endpoint.", null);
        if (!VinaUrlSafetyValidator.IsValidHttpOrHttpsUri(req.TargetUrl, out _))
            return (false, "TargetUrl phải là URL HTTP/HTTPS hợp lệ.", null);

        if (!env.IsEnvironment("Testing"))
        {
            var (isSafe, unsafeReason) = await VinaUrlSafetyValidator.ValidatePublicHttpUrlAsync(req.TargetUrl, logger, ct);
            if (!isSafe)
                return (false, unsafeReason ?? "URL đích không an toàn.", null);
        }

        var exists = await db.WebhookEndpoints.AnyAsync(x => x.EndpointCode.ToLower() == code.ToLower(), ct);
        if (exists)
            return (false, $"Endpoint '{code}' đã tồn tại.", null);

        var now = DateTime.UtcNow;
        var secret = string.IsNullOrWhiteSpace(req.SecretKey)
            ? "whsec_" + Guid.NewGuid().ToString("N")
            : req.SecretKey.Trim();

        var ep = new WebhookEndpoint
        {
            EndpointCode = code,
            Name = req.Name.Trim(),
            TargetUrl = req.TargetUrl.Trim(),
            SecretKey = secret,
            EventsCsv = string.IsNullOrWhiteSpace(req.EventsCsv) ? "contract.signed,invoice.issued" : req.EventsCsv.Trim(),
            IsActive = req.IsActive,
            TimeoutSeconds = Math.Clamp(req.TimeoutSeconds, 2, 30),
            MaxRetries = Math.Clamp(req.MaxRetries, 1, 10),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.WebhookEndpoints.Add(ep);
        await db.SaveChangesAsync(ct);
        return (true, $"Đã tạo Webhook Endpoint {ep.EndpointCode}.", ToDto(ep));
    }

    public async Task<(bool Ok, string Message, WebhookEndpointDto? Data)> UpdateEndpointAsync(
        long id,
        UpsertWebhookEndpointRequest req,
        CancellationToken ct = default)
    {
        if (req is null)
            return (false, "Dữ liệu cập nhật Endpoint không hợp lệ.", null);

        var ep = await db.WebhookEndpoints.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (ep is null)
            return (false, "Không tìm thấy Webhook Endpoint.", null);

        if (!VinaUrlSafetyValidator.IsValidHttpOrHttpsUri(req.TargetUrl, out _))
            return (false, "TargetUrl phải là URL HTTP/HTTPS hợp lệ.", null);

        if (!env.IsEnvironment("Testing"))
        {
            var (isSafe, unsafeReason) = await VinaUrlSafetyValidator.ValidatePublicHttpUrlAsync(req.TargetUrl, logger, ct);
            if (!isSafe)
                return (false, unsafeReason ?? "URL đích không an toàn.", null);
        }

        if (!string.IsNullOrWhiteSpace(req.Name)) ep.Name = req.Name.Trim();
        ep.TargetUrl = req.TargetUrl.Trim();
        if (!string.IsNullOrWhiteSpace(req.SecretKey)) ep.SecretKey = req.SecretKey.Trim();
        if (!string.IsNullOrWhiteSpace(req.EventsCsv)) ep.EventsCsv = req.EventsCsv.Trim();
        ep.IsActive = req.IsActive;
        ep.TimeoutSeconds = Math.Clamp(req.TimeoutSeconds, 2, 30);
        ep.MaxRetries = Math.Clamp(req.MaxRetries, 1, 10);
        ep.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return (true, $"Đã cập nhật Webhook Endpoint {ep.EndpointCode}.", ToDto(ep));
    }

    public async Task<WebhookDeliveriesResponse> ListDeliveriesAsync(
        string? status = null,
        string? eventType = null,
        long? endpointId = null,
        string? q = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var epStats = await db.WebhookEndpoints.AsNoTracking().Select(x => new { x.IsActive }).ToListAsync(ct);
        var attStats = await db.WebhookDeliveryAttempts.AsNoTracking().Select(x => new { x.Status, x.LatencyMs }).ToListAsync(ct);
        var dlqPending = await db.WebhookDlqs.AsNoTracking().CountAsync(x => x.Status == "DeadLetter", ct);

        var summary = new WebhookSummaryDto(
            TotalEndpoints: epStats.Count,
            ActiveEndpoints: epStats.Count(x => x.IsActive),
            TotalDeliveries: attStats.Count,
            DeliveredCount: attStats.Count(x => x.Status == "Delivered"),
            FailedCount: attStats.Count(x => x.Status == "Failed" || x.Status == "DeadLetter"),
            DlqPendingCount: dlqPending,
            ReplayedCount: attStats.Count(x => x.Status == "Replayed"),
            AvgLatencyMs: attStats.Count > 0 ? Math.Round(attStats.Average(x => x.LatencyMs), 1) : 0);

        var query = db.WebhookDeliveryAttempts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            query = query.Where(x => x.Status.ToLower() == st.ToLower());
        }
        if (!string.IsNullOrWhiteSpace(eventType))
        {
            var ev = eventType.Trim();
            query = query.Where(x => x.EventType.ToLower() == ev.ToLower());
        }
        if (endpointId.HasValue && endpointId.Value > 0)
            query = query.Where(x => x.EndpointId == endpointId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.EndpointCode, term) ||
                EF.Functions.Like(x.EventType, term) ||
                EF.Functions.Like(x.EventId, term) ||
                EF.Functions.Like(x.TargetUrl, term) ||
                EF.Functions.Like(x.PayloadJson, term));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.AttemptedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new WebhookDeliveriesResponse(page, pageSize, totalCount, totalPages, summary, items);
    }

    public async Task<WebhookDlqListResponse> ListDlqAsync(
        string? status = null,
        string? q = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.WebhookDlqs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            query = query.Where(x => x.Status.ToLower() == st.ToLower());
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.EndpointCode, term) ||
                EF.Functions.Like(x.EventType, term) ||
                EF.Functions.Like(x.EventId, term) ||
                EF.Functions.Like(x.FailureReason, term));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var items = await query
            .OrderByDescending(x => x.QuarantinedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new WebhookDlqListResponse(page, pageSize, totalCount, totalPages, items);
    }

    public async Task<ReplayWebhookResult> ReplayWebhookAsync(
        long deliveryOrDlqId,
        string actor,
        ReplayWebhookRequest? req = null,
        CancellationToken ct = default)
    {
        var attempt = await db.WebhookDeliveryAttempts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == deliveryOrDlqId, ct);

        WebhookDlq? dlqItem = null;
        if (attempt is not null)
        {
            dlqItem = await db.WebhookDlqs
                .FirstOrDefaultAsync(x => x.DeliveryAttemptId == attempt.Id, ct);
        }
        else
        {
            dlqItem = await db.WebhookDlqs.FirstOrDefaultAsync(x => x.Id == deliveryOrDlqId, ct);
            if (dlqItem is not null)
            {
                attempt = await db.WebhookDeliveryAttempts.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == dlqItem.DeliveryAttemptId, ct);
            }
        }

        if (attempt is null && dlqItem is null)
            return new ReplayWebhookResult(false, $"Không tìm thấy bản ghi giao dịch / DLQ #{deliveryOrDlqId}.", null, null);

        var endpointId = attempt?.EndpointId ?? dlqItem!.EndpointId;
        var endpoint = await db.WebhookEndpoints.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == endpointId, ct);

        var targetUrl = endpoint?.TargetUrl ?? attempt?.TargetUrl ?? dlqItem!.TargetUrl;
        var endpointCode = endpoint?.EndpointCode ?? attempt?.EndpointCode ?? dlqItem!.EndpointCode;
        var secret = endpoint?.SecretKey ?? "";
        var eventType = attempt?.EventType ?? dlqItem!.EventType;
        var eventId = attempt?.EventId ?? dlqItem!.EventId;
        var payloadJson = attempt?.PayloadJson ?? dlqItem!.PayloadJson;
        var timeoutSec = endpoint?.TimeoutSeconds ?? 10;
        var nextAttemptNo = (attempt?.AttemptNo ?? dlqItem?.RetryCount ?? 0) + 1;

        var dispatch = await DispatchSignedPayloadAsync(
            targetUrl,
            secret,
            eventType,
            eventId,
            payloadJson,
            timeoutSec,
            req?.SimulateSuccess ?? false,
            ct);

        var now = DateTime.UtcNow;
        var newAttempt = new WebhookDeliveryAttempt
        {
            EndpointId = endpointId,
            EndpointCode = endpointCode,
            TargetUrl = targetUrl,
            EventType = eventType,
            EventId = eventId,
            PayloadJson = payloadJson,
            HmacSignature = dispatch.Signature,
            AttemptNo = nextAttemptNo,
            HttpStatusCode = dispatch.StatusCode,
            Status = dispatch.Ok ? "Replayed" : "Failed",
            LatencyMs = dispatch.LatencyMs,
            ResponseBody = dispatch.ResponseBody,
            ErrorMessage = dispatch.ErrorMessage,
            AttemptedAtUtc = now
        };
        db.WebhookDeliveryAttempts.Add(newAttempt);

        if (dlqItem is not null)
        {
            dlqItem.RetryCount += 1;
            dlqItem.LastHttpStatusCode = dispatch.StatusCode;
            dlqItem.HmacSignature = dispatch.Signature;
            if (dispatch.Ok)
            {
                dlqItem.Status = "Replayed";
                dlqItem.ReplayedAtUtc = now;
                dlqItem.ReplayedBy = actor;
                dlqItem.FailureReason = "";
            }
            else
            {
                dlqItem.Status = "DeadLetter";
                dlqItem.FailureReason = dispatch.ErrorMessage ?? $"HTTP {dispatch.StatusCode}";
            }
        }

        await db.SaveChangesAsync(ct);

        var msg = dispatch.Ok
            ? $"Đã replay thành công sự kiện {eventId} tới {endpointCode} (HTTP {dispatch.StatusCode})."
            : $"Replay sự kiện {eventId} thất bại: {dispatch.ErrorMessage ?? $"HTTP {dispatch.StatusCode}"}.";

        return new ReplayWebhookResult(dispatch.Ok, msg, newAttempt, dlqItem);
    }

    public async Task<ReplayDlqBatchResult> ReplayDlqBatchAsync(
        ReplayDlqBatchRequest req,
        string actor,
        CancellationToken ct = default)
    {
        var ids = (req?.Ids ?? []).Distinct().ToList();
        if (ids.Count == 0)
        {
            ids = await db.WebhookDlqs
                .AsNoTracking()
                .Where(x => x.Status == "DeadLetter")
                .OrderBy(x => x.Id)
                .Select(x => x.DeliveryAttemptId > 0 ? x.DeliveryAttemptId : x.Id)
                .Take(50)
                .ToListAsync(ct);
        }

        var results = new List<ReplayWebhookResult>(ids.Count);
        int okCount = 0;
        int failCount = 0;

        foreach (var id in ids)
        {
            var r = await ReplayWebhookAsync(id, actor, new ReplayWebhookRequest(req?.SimulateSuccess ?? false), ct);
            results.Add(r);
            if (r.Ok) okCount++;
            else failCount++;
        }

        return new ReplayDlqBatchResult(ids.Count, okCount, failCount, results);
    }

    public async Task<ReplayWebhookResult> TestPingEndpointAsync(
        long endpointId,
        TestPingWebhookRequest? req,
        string actor,
        CancellationToken ct = default)
    {
        var endpoint = await db.WebhookEndpoints.AsNoTracking().FirstOrDefaultAsync(x => x.Id == endpointId, ct);
        if (endpoint is null)
            return new ReplayWebhookResult(false, $"Không tìm thấy Webhook Endpoint #{endpointId}.", null, null);

        var now = DateTime.UtcNow;
        var eventId = "evt_ping_" + Guid.NewGuid().ToString("N")[..10];
        var eventType = string.IsNullOrWhiteSpace(req?.EventType) ? "webhook.ping" : req!.EventType!.Trim();
        var payloadJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            @event = eventType,
            eventId,
            endpointCode = endpoint.EndpointCode,
            actor,
            sentAtUtc = now.ToString("O")
        });

        var dispatch = await DispatchSignedPayloadAsync(
            endpoint.TargetUrl,
            endpoint.SecretKey,
            eventType,
            eventId,
            payloadJson,
            endpoint.TimeoutSeconds,
            req?.SimulateSuccess ?? false,
            ct);

        var attempt = new WebhookDeliveryAttempt
        {
            EndpointId = endpoint.Id,
            EndpointCode = endpoint.EndpointCode,
            TargetUrl = endpoint.TargetUrl,
            EventType = eventType,
            EventId = eventId,
            PayloadJson = payloadJson,
            HmacSignature = dispatch.Signature,
            AttemptNo = 1,
            HttpStatusCode = dispatch.StatusCode,
            Status = dispatch.Ok ? "Delivered" : "DeadLetter",
            LatencyMs = dispatch.LatencyMs,
            ResponseBody = dispatch.ResponseBody,
            ErrorMessage = dispatch.ErrorMessage,
            AttemptedAtUtc = now
        };
        db.WebhookDeliveryAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);

        WebhookDlq? dlq = null;
        if (!dispatch.Ok)
        {
            dlq = new WebhookDlq
            {
                DeliveryAttemptId = attempt.Id,
                EndpointId = endpoint.Id,
                EndpointCode = endpoint.EndpointCode,
                TargetUrl = endpoint.TargetUrl,
                EventType = eventType,
                EventId = eventId,
                PayloadJson = payloadJson,
                HmacSignature = dispatch.Signature,
                RetryCount = 1,
                LastHttpStatusCode = dispatch.StatusCode,
                FailureReason = dispatch.ErrorMessage ?? $"HTTP {dispatch.StatusCode}",
                Status = "DeadLetter",
                QuarantinedAtUtc = now
            };
            db.WebhookDlqs.Add(dlq);
            await db.SaveChangesAsync(ct);
        }

        var msg = dispatch.Ok
            ? $"Test-Ping tới {endpoint.EndpointCode} thành công (HTTP {dispatch.StatusCode}, {dispatch.LatencyMs} ms)."
            : $"Test-Ping tới {endpoint.EndpointCode} thất bại ({dispatch.ErrorMessage ?? $"HTTP {dispatch.StatusCode}"}) — đã đưa vào DLQ.";

        return new ReplayWebhookResult(dispatch.Ok, msg, attempt, dlq);
    }

    private sealed record DispatchOutcome(
        bool Ok,
        int StatusCode,
        long LatencyMs,
        string Signature,
        string? ResponseBody,
        string? ErrorMessage);

    private async Task<DispatchOutcome> DispatchSignedPayloadAsync(
        string targetUrl,
        string secret,
        string eventType,
        string eventId,
        string payloadJson,
        int timeoutSeconds,
        bool simulateSuccess,
        CancellationToken ct)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var signature = HmacSignatureHelper.ComputeSignature(secret, payloadJson, timestamp);

        if (simulateSuccess)
        {
            return new DispatchOutcome(
                Ok: true,
                StatusCode: 200,
                LatencyMs: 24,
                Signature: signature,
                ResponseBody: "{\"ok\":true,\"mode\":\"simulated-replay\"}",
                ErrorMessage: null);
        }

        if (!VinaUrlSafetyValidator.IsValidHttpOrHttpsUri(targetUrl, out _))
        {
            return new DispatchOutcome(false, 0, 0, signature, null, "URL đích không hợp lệ.");
        }

        if (!env.IsEnvironment("Testing"))
        {
            var (isSafe, unsafeReason) = await VinaUrlSafetyValidator.ValidatePublicHttpUrlAsync(targetUrl, logger, ct);
            if (!isSafe)
            {
                return new DispatchOutcome(false, 0, 0, signature, null, unsafeReason ?? "URL đích bị chặn bởi chính sách SSRF.");
            }
        }

        var sw = Stopwatch.StartNew();
        try
        {
            using var client = httpFactory.CreateClient("webhook");
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(timeoutSeconds, 2, 30));
            using var msg = new HttpRequestMessage(HttpMethod.Post, targetUrl);
            msg.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
            msg.Headers.TryAddWithoutValidation("X-VinaCore-Event", eventType);
            msg.Headers.TryAddWithoutValidation("X-VinaCore-Delivery", eventId);
            msg.Headers.TryAddWithoutValidation("X-VinaCore-Timestamp", timestamp);
            msg.Headers.TryAddWithoutValidation("X-VinaCore-Signature", signature);

            using var resp = await client.SendAsync(msg, ct);
            sw.Stop();
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (body.Length > 1000) body = body[..1000];
            var ok = (int)resp.StatusCode is >= 200 and < 300;
            return new DispatchOutcome(
                Ok: ok,
                StatusCode: (int)resp.StatusCode,
                LatencyMs: sw.ElapsedMilliseconds,
                Signature: signature,
                ResponseBody: body,
                ErrorMessage: ok ? null : $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            logger.LogWarning(ex, "Webhook dispatch failed for {EventId} to {TargetUrl}.", eventId, targetUrl);
            return new DispatchOutcome(
                Ok: false,
                StatusCode: 0,
                LatencyMs: sw.ElapsedMilliseconds,
                Signature: signature,
                ResponseBody: null,
                ErrorMessage: ex.Message);
        }
    }
}
