using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Endpoints;
using MiniContract.Models;

namespace MiniContract.Services;

public sealed record WorkerCycleResult(
    bool Ok,
    string ExecutedAtUtc,
    int RemindedCount,
    int ExpiredBatchesCount,
    int ExpiredRecipientsCount,
    int ExpiredContractsCount,
    List<string> Actions);

public sealed record WorkerStatusSnapshot(
    bool IsRunning,
    string LastCycleAtUtc,
    int TotalCycles,
    int TotalAutoRemindersSent,
    int TotalAutoExpired);

/// <summary>
/// BackgroundService tự động nhắc ký sau 24h/72h cho BulkEnvelopeJob &amp; thu hồi/hết hạn khi quá ExpiresAt.
/// </summary>
public sealed class EnvelopeExpiryAndReminderWorker(
    IServiceProvider services,
    IConfiguration cfg,
    IHostEnvironment env,
    ILogger<EnvelopeExpiryAndReminderWorker> logger) : BackgroundService
{
    private static readonly object StatsLock = new();
    private static bool _isRunning;
    private static string _lastCycleAtUtc = "";
    private static int _totalCycles;
    private static int _totalAutoRemindersSent;
    private static int _totalAutoExpired;

    public static WorkerStatusSnapshot GetSnapshot()
    {
        lock (StatsLock)
        {
            return new WorkerStatusSnapshot(
                _isRunning,
                _lastCycleAtUtc,
                _totalCycles,
                _totalAutoRemindersSent,
                _totalAutoExpired);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (env.IsEnvironment("Testing"))
            return;

        var connStr = ResolveConnectionString(cfg);
        lock (StatsLock) _isRunning = true;

        try
        {
            // Chờ tạo bảng xong: trên PostgreSQL trống việc này chạy nền và mất hơn 5 giây
            await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ExecuteSweepAsync(connStr, services, null, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "[EnvelopeExpiryAndReminderWorker] Cycle failed cleanly.");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }
        finally
        {
            lock (StatsLock) _isRunning = false;
        }
    }

    public static async Task<WorkerCycleResult> ExecuteSweepAsync(
        string connectionString,
        IServiceProvider? services,
        DateTime? simulatedUtcNow = null,
        CancellationToken ct = default,
        Guid? orgId = null)
    {
        var utcNow = (simulatedUtcNow ?? DateTime.UtcNow).ToUniversalTime();
        var nowIso = utcNow.ToString("O");
        var actions = new List<string>();
        int remindedCount = 0;
        int expiredBatchesCount = 0;
        int expiredRecipientsCount = 0;
        int expiredContractsCount = 0;

        await using var conn = await BulkEnvelopeEndpoints.OpenAndEnsureAsync(connectionString, ct);
        var batches = await BulkEnvelopeEndpoints.LoadBatchesAsync(conn, orgId, ct);
        var jobs = await BulkEnvelopeEndpoints.LoadJobsAsync(conn, orgId, ct);
        var jobByBatch = jobs.ToDictionary(j => j.BatchId);

        foreach (var batch in batches)
        {
            if (!jobByBatch.TryGetValue(batch.Id, out var job))
                continue;

            if (string.Equals(job.Status, "Completed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(job.Status, "Expired", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // 1. Auto-expire check when ExpiresAt <= utcNow
            if (job.AutoExpireEnabled
                && DateTime.TryParse(job.ExpiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var expiresAt)
                && expiresAt <= utcNow)
            {
                int batchExpiredRecs = 0;
                foreach (var rec in batch.Recipients)
                {
                    if (string.Equals(rec.Status, "Signed", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(rec.Status, "Expired", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var prev = rec.Status;
                    rec.Status = "Expired";
                    rec.AuditEntries.Insert(0, new BulkEnvelopeEndpoints.AuditDiffEntry
                    {
                        ActionLabel = "Thu hồi tự động do quá hạn ký (EnvelopeExpiryAndReminderWorker)",
                        Actor = "EnvelopeExpiryAndReminderWorker",
                        ActorRole = "BackgroundService",
                        Timestamp = nowIso,
                        Note = $"Hồ sơ quá hạn lúc {expiresAt:dd/MM/yyyy HH:mm} UTC — tự động thu hồi liên kết ký.",
                        Before = new Dictionary<string, object?> { ["status"] = prev },
                        After = new Dictionary<string, object?> { ["status"] = "Expired" }
                    });
                    rec.AuditJson = JsonSerializer.Serialize(rec.AuditEntries, BulkEnvelopeEndpoints.JsonOpts);
                    await BulkEnvelopeEndpoints.UpdateRecipientAsync(conn, rec, ct);
                    batchExpiredRecs++;
                    expiredRecipientsCount++;
                }

                var prevBatchStatus = batch.Status;
                BulkEnvelopeEndpoints.RecomputeBatchMetrics(batch);
                batch.Status = "Expired";
                batch.UpdatedAtUtc = nowIso;
                batch.AuditEntries.Insert(0, new BulkEnvelopeEndpoints.AuditDiffEntry
                {
                    ActionLabel = $"Thu hồi tự động Lô quá hạn ({batchExpiredRecs} hồ sơ)",
                    Actor = "EnvelopeExpiryAndReminderWorker",
                    ActorRole = "BackgroundService",
                    Timestamp = nowIso,
                    Note = $"Quá hạn ExpiresAt ({expiresAt:O}).",
                    Before = new Dictionary<string, object?> { ["batchStatus"] = prevBatchStatus },
                    After = new Dictionary<string, object?> { ["batchStatus"] = "Expired", ["expiredRecipients"] = batchExpiredRecs }
                });
                batch.AuditJson = JsonSerializer.Serialize(batch.AuditEntries, BulkEnvelopeEndpoints.JsonOpts);
                await BulkEnvelopeEndpoints.UpdateBatchOnlyAsync(conn, batch, ct);

                job.Status = "Expired";
                job.FailedCount = batch.Recipients.Count(r => string.Equals(r.Status, "Expired", StringComparison.OrdinalIgnoreCase));
                job.SignedCount = batch.SignedCount;
                job.LastRunAtUtc = nowIso;
                job.UpdatedAtUtc = nowIso;
                await BulkEnvelopeEndpoints.UpdateJobAsync(conn, job, ct);

                expiredBatchesCount++;
                actions.Add($"EXPIRE {batch.BatchCode}: thu hồi {batchExpiredRecs} phong bì quá hạn.");
                continue;
            }

            // 2. Auto-reminder check (24h / 72h interval)
            var intervalHours = job.ReminderIntervalHours is 24 or 72 ? job.ReminderIntervalHours : 24;
            int batchReminded = 0;

            foreach (var rec in batch.Recipients)
            {
                if (rec.Status is not ("Sent" or "Opened" or "Reminded"))
                    continue;

                var baselineRaw = !string.IsNullOrWhiteSpace(rec.LastRemindedAtUtc)
                    ? rec.LastRemindedAtUtc
                    : (!string.IsNullOrWhiteSpace(rec.LastSentAtUtc) ? rec.LastSentAtUtc : batch.DispatchedAtUtc);

                if (!DateTime.TryParse(baselineRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var baselineUtc))
                    continue;

                var elapsedHours = (utcNow - baselineUtc).TotalHours;
                if (elapsedHours < intervalHours)
                    continue;

                var prevStatus = rec.Status;
                var prevCount = rec.RemindCount;
                rec.Status = "Reminded";
                rec.RemindCount += 1;
                rec.LastRemindedAtUtc = nowIso;
                rec.AuditEntries.Insert(0, new BulkEnvelopeEndpoints.AuditDiffEntry
                {
                    ActionLabel = $"Tự động nhắc ký chu kỳ {intervalHours}h (#{rec.RemindCount})",
                    Actor = "EnvelopeExpiryAndReminderWorker",
                    ActorRole = "BackgroundService",
                    Timestamp = nowIso,
                    Note = $"Đã qua {Math.Floor(elapsedHours)}h kể từ lần gửi/nhắc trước — gửi nhắc tự động qua Email + Zalo ZNS.",
                    Before = new Dictionary<string, object?> { ["status"] = prevStatus, ["remindCount"] = prevCount },
                    After = new Dictionary<string, object?> { ["status"] = "Reminded", ["remindCount"] = rec.RemindCount, ["lastRemindedAtUtc"] = nowIso }
                });
                rec.AuditJson = JsonSerializer.Serialize(rec.AuditEntries, BulkEnvelopeEndpoints.JsonOpts);
                await BulkEnvelopeEndpoints.UpdateRecipientAsync(conn, rec, ct);
                batchReminded++;
                remindedCount++;
            }

            if (batchReminded > 0)
            {
                BulkEnvelopeEndpoints.RecomputeBatchMetrics(batch);
                batch.UpdatedAtUtc = nowIso;
                batch.AuditEntries.Insert(0, new BulkEnvelopeEndpoints.AuditDiffEntry
                {
                    ActionLabel = $"Worker nhắc ký tự động ({batchReminded} người nhận · chu kỳ {intervalHours}h)",
                    Actor = "EnvelopeExpiryAndReminderWorker",
                    ActorRole = "BackgroundService",
                    Timestamp = nowIso,
                    Note = $"Tự động nhắc {batchReminded} hồ sơ quá mốc {intervalHours}h chưa ký.",
                    Before = new Dictionary<string, object?> { ["remindedCount"] = batch.RemindedCount - batchReminded },
                    After = new Dictionary<string, object?> { ["remindedCount"] = batch.RemindedCount, ["batchStatus"] = batch.Status }
                });
                batch.AuditJson = JsonSerializer.Serialize(batch.AuditEntries, BulkEnvelopeEndpoints.JsonOpts);
                await BulkEnvelopeEndpoints.UpdateBatchOnlyAsync(conn, batch, ct);

                job.Status = batch.SignedCount == batch.TotalRecipients ? "Completed" : "Reminding";
                job.SentCount = batch.Recipients.Count(r => !string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase));
                job.SignedCount = batch.SignedCount;
                job.LastRunAtUtc = nowIso;
                job.NextReminderAtUtc = utcNow.AddHours(intervalHours).ToString("O");
                job.UpdatedAtUtc = nowIso;
                await BulkEnvelopeEndpoints.UpdateJobAsync(conn, job, ct);

                actions.Add($"REMIND {batch.BatchCode} ({intervalHours}h): nhắc tự động {batchReminded} người nhận.");
            }
        }

        // 3. Auto-expire EF Core Contracts whose EffDateEnd has passed and still awaiting signatures
        if (services != null)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetService<AppDbContext>();
            if (db != null)
            {
                var overdueContracts = await db.Contracts
                    .IgnoreQueryFilters()
                    .Where(c => (orgId == null || c.OrgId == orgId) &&
                        (c.Status == ContractStatus.Sent || c.Status == ContractStatus.PartiallySigned)
                        && c.EffDateEnd != null
                        && c.EffDateEnd < utcNow.Date
                        && c.WorkflowStage != "Expired"
                        && c.WorkflowStage != "Terminated"
                        && c.WorkflowStage != "FullyExecuted")
                    .ToListAsync(ct);

                foreach (var c in overdueContracts)
                {
                    var fromStage = c.WorkflowStage;
                    c.WorkflowStage = "Expired";
                    c.EffStatus = EffStatus.Finished;
                    c.UpdatedAt = utcNow;
                    db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
                    {
                        OrgId = c.OrgId,
                        ContractId = c.Id,
                        ContractCode = c.Code,
                        FromStage = fromStage,
                        ToStage = "Expired",
                        SigningMode = c.SigningMode,
                        Action = "AUTO_EXPIRE",
                        Actor = "EnvelopeExpiryAndReminderWorker",
                        Note = $"Hợp đồng quá hạn hiệu lực ({c.EffDateEnd:dd/MM/yyyy}) — tự động chuyển Expired.",
                        CreatedAtUtc = utcNow
                    });
                    db.ActAs(c.OrgId); // mỗi hợp đồng thuộc một tổ chức khác nhau nên lưu riêng
                    await db.SaveChangesAsync(ct);
                    expiredContractsCount++;
                    actions.Add($"EXPIRE CONTRACT {c.Code}: quá hạn {c.EffDateEnd:dd/MM/yyyy}.");
                }
            }
        }

        lock (StatsLock)
        {
            _lastCycleAtUtc = nowIso;
            _totalCycles += 1;
            _totalAutoRemindersSent += remindedCount;
            _totalAutoExpired += expiredBatchesCount + expiredContractsCount;
        }

        return new WorkerCycleResult(
            Ok: true,
            ExecutedAtUtc: nowIso,
            RemindedCount: remindedCount,
            ExpiredBatchesCount: expiredBatchesCount,
            ExpiredRecipientsCount: expiredRecipientsCount,
            ExpiredContractsCount: expiredContractsCount,
            Actions: actions);
    }

    private static string ResolveConnectionString(IConfiguration cfg) =>
        Environment.GetEnvironmentVariable("CONNECTION_STRING")
        ?? Environment.GetEnvironmentVariable("DATABASE_URL")
        ?? cfg.GetConnectionString("DefaultConnection")
        ?? "Data Source=minicontract.db";
}
