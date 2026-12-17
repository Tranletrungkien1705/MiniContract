using System.Collections.Concurrent;
using System.Data.Common;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using MiniContract.Data;
using Npgsql;

namespace MiniContract.Endpoints;

public static class BulkEnvelopeEndpoints
{
    private static readonly ConcurrentDictionary<string, byte> InitializedConnections = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim InitGate = new(1, 1);

    internal static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public sealed record ImportCsvBatchRequest(
        string? Title,
        string? TemplateCode,
        string? Category,
        string CsvText,
        string? CreatedBy,
        int? ReminderIntervalHours = null,
        string? ExpiresAt = null,
        int? ExpiresInDays = null);

    public sealed record DispatchBatchRequest(
        string? DispatchedBy,
        string? Note,
        int? ReminderIntervalHours = null,
        string? ExpiresAt = null);

    public sealed record BatchRemindRequest(
        List<long> RecipientIds,
        string? RemindedBy,
        string? Channel,
        string? Message);

    public sealed record UpdateJobScheduleRequest(
        int? ReminderIntervalHours,
        string? ExpiresAt,
        bool? AutoExpireEnabled);

    public sealed record RunWorkerCycleRequest(
        string? SimulatedUtcNow = null);

    public sealed class BulkEnvelopeJobDto
    {
        public long Id { get; set; }
        public long BatchId { get; set; }
        public string BatchCode { get; set; } = "";
        public string TemplateId { get; set; } = "";
        public int TotalRows { get; set; }
        public int SentCount { get; set; }
        public int SignedCount { get; set; }
        public int FailedCount { get; set; }
        public int ReminderIntervalHours { get; set; } = 24;
        public string ExpiresAt { get; set; } = "";
        public string NextReminderAtUtc { get; set; } = "";
        public string LastRunAtUtc { get; set; } = "";
        public bool AutoExpireEnabled { get; set; } = true;
        public string Status { get; set; } = "Queued";
        public string CreatedAtUtc { get; set; } = "";
        public string UpdatedAtUtc { get; set; } = "";
    }

    internal sealed class AuditDiffEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
        public string ActionLabel { get; set; } = "Cập nhật lô ký hàng loạt";
        public string Actor { get; set; } = "Quản trị Hợp đồng";
        public string ActorRole { get; set; } = "Pháp chế / Nhân sự";
        public string Timestamp { get; set; } = DateTime.UtcNow.ToString("O");
        public string Note { get; set; } = "";
        public Dictionary<string, object?> Before { get; set; } = new();
        public Dictionary<string, object?> After { get; set; } = new();
    }

    internal sealed class BulkRecipientRow
    {
        public long Id { get; set; }
        public long BatchId { get; set; }
        public string EnvelopeCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string TaxOrCccd { get; set; } = "";
        public string Position { get; set; } = "";
        public decimal SalaryVnd { get; set; }
        public string Status { get; set; } = "Draft";
        public int RemindCount { get; set; }
        public string LastSentAtUtc { get; set; } = "";
        public string LastRemindedAtUtc { get; set; } = "";
        public string SignedAtUtc { get; set; } = "";
        public string MergedSummary { get; set; } = "";
        public string AuditJson { get; set; } = "[]";
        public List<AuditDiffEntry> AuditEntries { get; set; } = [];
    }

    internal sealed class BulkBatchRow
    {
        public long Id { get; set; }
        public string BatchCode { get; set; } = "";
        public string Title { get; set; } = "";
        public string TemplateCode { get; set; } = "";
        public string Category { get; set; } = "";
        public string Status { get; set; } = "Draft";
        public int TotalRecipients { get; set; }
        public int SentCount { get; set; }
        public int OpenedCount { get; set; }
        public int SignedCount { get; set; }
        public int RemindedCount { get; set; }
        public decimal TotalValueVnd { get; set; }
        public string CreatedBy { get; set; } = "";
        public string DispatchedAtUtc { get; set; } = "";
        public string AuditJson { get; set; } = "[]";
        public string UpdatedAtUtc { get; set; } = "";
        public string CreatedAtUtc { get; set; } = "";
        public List<BulkRecipientRow> Recipients { get; set; } = [];
        public List<AuditDiffEntry> AuditEntries { get; set; } = [];
    }

    private sealed record ParsedCsvRecipient(string FullName, string Email, string TaxOrCccd, string Position, decimal SalaryVnd);

    public static void MapBulkEnvelopeEndpoints(this WebApplication app, string connectionString)
    {
        var group = app.MapGroup("/api/v1/bulk-envelope").RequireAuthorization();
        var envBulkGroup = app.MapGroup("/api/v1/envelopes/bulk-send").RequireAuthorization();

        group.MapGet("/summary", async (CancellationToken ct) =>
        {
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var batches = await LoadBatchesAsync(conn, ct);
            var allRec = batches.SelectMany(b => b.Recipients).ToList();

            var totalBatches = batches.Count;
            var totalRecipients = allRec.Count;
            var draftCount = allRec.Count(r => string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase));
            var sentCount = allRec.Count(r => string.Equals(r.Status, "Sent", StringComparison.OrdinalIgnoreCase));
            var openedCount = allRec.Count(r => string.Equals(r.Status, "Opened", StringComparison.OrdinalIgnoreCase));
            var signedCount = allRec.Count(r => string.Equals(r.Status, "Signed", StringComparison.OrdinalIgnoreCase));
            var remindedCount = allRec.Count(r => string.Equals(r.Status, "Reminded", StringComparison.OrdinalIgnoreCase));
            var unsignedCount = totalRecipients - signedCount;
            var completionRatePct = totalRecipients == 0 ? 0.0 : Math.Round(signedCount * 100.0 / totalRecipients, 1);
            var totalValueVnd = allRec.Sum(r => r.SalaryVnd);

            return Results.Ok(new
            {
                totalBatches,
                totalRecipients,
                draftCount,
                sentCount,
                openedCount,
                signedCount,
                remindedCount,
                unsignedCount,
                completionRatePct,
                totalValueVnd
            });
        });

        group.MapGet("/batches", async (string? q, string? status, string? category, CancellationToken ct) =>
        {
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var batches = await LoadBatchesAsync(conn, ct);

            IEnumerable<BulkBatchRow> filtered = batches;
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                filtered = filtered.Where(b =>
                    b.BatchCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || b.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || b.TemplateCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || b.Category.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || b.Recipients.Any(r =>
                        r.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || r.Email.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || r.TaxOrCccd.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || r.EnvelopeCode.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                var st = status.Trim();
                filtered = filtered.Where(b => string.Equals(b.Status, st, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                var cat = category.Trim();
                filtered = filtered.Where(b => string.Equals(b.Category, cat, StringComparison.OrdinalIgnoreCase));
            }

            var batchList = filtered.ToList();
            var flatRecipients = batchList.SelectMany(b => b.Recipients.Select(r => ToRecipientDto(r, b))).ToList();

            return Results.Ok(new
            {
                total = batchList.Count,
                totalRecipients = flatRecipients.Count,
                batches = batchList.Select(ToBatchDto).ToList(),
                recipients = flatRecipients
            });
        });

        group.MapPost("/batches/import-csv", async (ImportCsvBatchRequest dto, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.CsvText))
                return Results.BadRequest(new { error = "Cần nội dung CSV (FullName,Email,TaxOrCccd,Position,SalaryVnd)." });

            var (validRows, dupCount, invalidCount, skippedDetails) = ParseAndDeduplicateCsv(dto.CsvText);
            if (validRows.Count == 0)
            {
                return Results.BadRequest(new
                {
                    error = "Không có dòng người nhận hợp lệ nào trong dữ liệu CSV.",
                    duplicateSkippedCount = dupCount,
                    invalidSkippedCount = invalidCount,
                    skippedDetails
                });
            }

            var isPg = DbUtil.IsPostgres(connectionString);
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);

            var nowIso = DateTime.UtcNow.ToString("O");
            var actor = !string.IsNullOrWhiteSpace(dto.CreatedBy)
                ? dto.CreatedBy.Trim()
                : (user.Identity?.Name ?? user.FindFirst("name")?.Value ?? user.FindFirst("email")?.Value ?? "Nhân sự / Pháp chế");

            var seqNum = await NextBatchSequenceAsync(conn, ct);
            var batchCode = $"BLK-{DateTime.UtcNow:yyyy}-{seqNum:D3}";
            var title = string.IsNullOrWhiteSpace(dto.Title) ? $"Lô ký Mail-Merge CSV ({validRows.Count} hồ sơ)" : dto.Title.Trim();
            var templateCode = string.IsNullOrWhiteSpace(dto.TemplateCode) ? "HDLD-2026-STD" : dto.TemplateCode.Trim().ToUpperInvariant();
            var category = string.IsNullOrWhiteSpace(dto.Category) ? "HĐLĐ" : dto.Category.Trim();

            var batch = new BulkBatchRow
            {
                BatchCode = batchCode,
                Title = title,
                TemplateCode = templateCode,
                Category = category,
                Status = "Draft",
                CreatedBy = actor,
                CreatedAtUtc = nowIso,
                UpdatedAtUtc = nowIso,
                Recipients = []
            };

            for (var i = 0; i < validRows.Count; i++)
            {
                var r = validRows[i];
                var envCode = $"{batchCode}-{(i + 1):D4}";
                var summary = $"Trộn {templateCode}: {r.FullName} · {r.Position} · {r.SalaryVnd:N0} đ";
                batch.Recipients.Add(new BulkRecipientRow
                {
                    EnvelopeCode = envCode,
                    FullName = r.FullName,
                    Email = r.Email,
                    TaxOrCccd = r.TaxOrCccd,
                    Position = r.Position,
                    SalaryVnd = r.SalaryVnd,
                    Status = "Draft",
                    RemindCount = 0,
                    MergedSummary = summary,
                    AuditEntries =
                    [
                        new AuditDiffEntry
                        {
                            ActionLabel = "Khởi tạo phong bì ký từ CSV Mail-Merge",
                            Actor = actor,
                            ActorRole = "Trưởng lô ký",
                            Timestamp = nowIso,
                            Note = summary,
                            Before = new Dictionary<string, object?> { ["status"] = "None" },
                            After = new Dictionary<string, object?> { ["status"] = "Draft", ["email"] = r.Email, ["salaryVnd"] = r.SalaryVnd }
                        }
                    ]
                });
            }

            RecomputeBatchMetrics(batch);
            var importAudit = new AuditDiffEntry
            {
                ActionLabel = "Nhập CSV Mail-Merge tạo Lô ký hàng loạt",
                Actor = actor,
                ActorRole = "Nhân sự / Pháp chế",
                Timestamp = nowIso,
                Note = $"Hợp lệ: {validRows.Count} · Loại trùng lặp: {dupCount} · Bỏ qua lỗi: {invalidCount}",
                Before = new Dictionary<string, object?> { ["batchStatus"] = "None", ["totalRecipients"] = 0 },
                After = new Dictionary<string, object?> { ["batchCode"] = batch.BatchCode, ["batchStatus"] = batch.Status, ["totalRecipients"] = batch.TotalRecipients, ["duplicateSkipped"] = dupCount }
            };
            batch.AuditEntries.Insert(0, importAudit);
            batch.AuditJson = JsonSerializer.Serialize(batch.AuditEntries, JsonOpts);

            var batchId = await InsertBatchWithRecipientsAsync(conn, isPg, batch, ct);
            var reminderHours = dto.ReminderIntervalHours is 24 or 72 ? dto.ReminderIntervalHours.Value : 24;
            var expiresAtIso = ResolveExpiresAtIso(dto.ExpiresAt, dto.ExpiresInDays ?? 7);
            var job = new BulkEnvelopeJobDto
            {
                BatchId = batchId,
                BatchCode = batch.BatchCode,
                TemplateId = batch.TemplateCode,
                TotalRows = batch.TotalRecipients,
                SentCount = 0,
                SignedCount = 0,
                FailedCount = invalidCount,
                ReminderIntervalHours = reminderHours,
                ExpiresAt = expiresAtIso,
                NextReminderAtUtc = DateTime.UtcNow.AddHours(reminderHours).ToString("O"),
                LastRunAtUtc = "",
                AutoExpireEnabled = true,
                Status = "Queued",
                CreatedAtUtc = nowIso,
                UpdatedAtUtc = nowIso
            };
            await InsertJobAsync(conn, isPg, job, ct);

            var saved = await LoadBatchByIdAsync(conn, batchId, ct);

            return Results.Ok(new
            {
                batch = ToBatchDto(saved!),
                job,
                importedCount = validRows.Count,
                duplicateSkippedCount = dupCount,
                invalidSkippedCount = invalidCount,
                skippedDetails,
                auditEntry = importAudit
            });
        });

        envBulkGroup.MapPost("/import-csv", async (ImportCsvBatchRequest dto, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.CsvText))
                return Results.BadRequest(new { error = "Cần nội dung CSV (FullName,Email,TaxOrCccd,Position,SalaryVnd)." });

            var (validRows, dupCount, invalidCount, skippedDetails) = ParseAndDeduplicateCsv(dto.CsvText);
            if (validRows.Count == 0)
            {
                return Results.BadRequest(new
                {
                    error = "Không có dòng người nhận hợp lệ nào trong dữ liệu CSV.",
                    duplicateSkippedCount = dupCount,
                    invalidSkippedCount = invalidCount,
                    skippedDetails
                });
            }

            var isPg = DbUtil.IsPostgres(connectionString);
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);

            var now = DateTime.UtcNow;
            var nowIso = now.ToString("O");
            var actor = !string.IsNullOrWhiteSpace(dto.CreatedBy)
                ? dto.CreatedBy.Trim()
                : (user.Identity?.Name ?? user.FindFirst("name")?.Value ?? user.FindFirst("email")?.Value ?? "Nhân sự / Pháp chế");

            var seqNum = await NextBatchSequenceAsync(conn, ct);
            var batchCode = $"BLK-{now:yyyy}-{seqNum:D3}";
            var title = string.IsNullOrWhiteSpace(dto.Title) ? $"Lô ký Mail-Merge CSV ({validRows.Count} hồ sơ)" : dto.Title.Trim();
            var templateCode = string.IsNullOrWhiteSpace(dto.TemplateCode) ? "HDLD-2026-STD" : dto.TemplateCode.Trim().ToUpperInvariant();
            var category = string.IsNullOrWhiteSpace(dto.Category) ? "HĐLĐ" : dto.Category.Trim();

            var batch = new BulkBatchRow
            {
                BatchCode = batchCode,
                Title = title,
                TemplateCode = templateCode,
                Category = category,
                Status = "Draft",
                CreatedBy = actor,
                CreatedAtUtc = nowIso,
                UpdatedAtUtc = nowIso,
                Recipients = []
            };

            for (var i = 0; i < validRows.Count; i++)
            {
                var r = validRows[i];
                var envCode = $"{batchCode}-{(i + 1):D4}";
                var summary = $"Trộn {templateCode}: {r.FullName} · {r.Position} · {r.SalaryVnd:N0} đ";
                batch.Recipients.Add(new BulkRecipientRow
                {
                    EnvelopeCode = envCode,
                    FullName = r.FullName,
                    Email = r.Email,
                    TaxOrCccd = r.TaxOrCccd,
                    Position = r.Position,
                    SalaryVnd = r.SalaryVnd,
                    Status = "Draft",
                    RemindCount = 0,
                    MergedSummary = summary,
                    AuditEntries =
                    [
                        new AuditDiffEntry
                        {
                            ActionLabel = "Khởi tạo phong bì ký từ CSV Mail-Merge",
                            Actor = actor,
                            ActorRole = "Trưởng lô ký",
                            Timestamp = nowIso,
                            Note = summary,
                            Before = new Dictionary<string, object?> { ["status"] = "None" },
                            After = new Dictionary<string, object?> { ["status"] = "Draft", ["email"] = r.Email, ["salaryVnd"] = r.SalaryVnd }
                        }
                    ]
                });
            }

            RecomputeBatchMetrics(batch);
            var importAudit = new AuditDiffEntry
            {
                ActionLabel = "Nhập CSV Mail-Merge tạo BulkEnvelopeJob",
                Actor = actor,
                ActorRole = "Nhân sự / Pháp chế",
                Timestamp = nowIso,
                Note = $"Hợp lệ: {validRows.Count} · Loại trùng lặp: {dupCount} · Bỏ qua lỗi: {invalidCount}",
                Before = new Dictionary<string, object?> { ["batchStatus"] = "None", ["totalRecipients"] = 0 },
                After = new Dictionary<string, object?> { ["batchCode"] = batch.BatchCode, ["batchStatus"] = batch.Status, ["totalRecipients"] = batch.TotalRecipients, ["duplicateSkipped"] = dupCount }
            };
            batch.AuditEntries.Insert(0, importAudit);
            batch.AuditJson = JsonSerializer.Serialize(batch.AuditEntries, JsonOpts);

            var batchId = await InsertBatchWithRecipientsAsync(conn, isPg, batch, ct);
            var reminderHours = dto.ReminderIntervalHours is 24 or 72 ? dto.ReminderIntervalHours.Value : 24;
            var expiresAtIso = ResolveExpiresAtIso(dto.ExpiresAt, dto.ExpiresInDays ?? 7);
            var job = new BulkEnvelopeJobDto
            {
                BatchId = batchId,
                BatchCode = batch.BatchCode,
                TemplateId = batch.TemplateCode,
                TotalRows = batch.TotalRecipients,
                SentCount = 0,
                SignedCount = 0,
                FailedCount = invalidCount,
                ReminderIntervalHours = reminderHours,
                ExpiresAt = expiresAtIso,
                NextReminderAtUtc = now.AddHours(reminderHours).ToString("O"),
                LastRunAtUtc = "",
                AutoExpireEnabled = true,
                Status = "Queued",
                CreatedAtUtc = nowIso,
                UpdatedAtUtc = nowIso
            };
            await InsertJobAsync(conn, isPg, job, ct);

            var saved = await LoadBatchByIdAsync(conn, batchId, ct);
            return Results.Ok(new
            {
                batch = ToBatchDto(saved!),
                job,
                importedCount = validRows.Count,
                duplicateSkippedCount = dupCount,
                invalidSkippedCount = invalidCount,
                skippedDetails,
                auditEntry = importAudit
            });
        });

        group.MapPost("/batches/{id:long}/dispatch", async (long id, DispatchBatchRequest? dto, ClaimsPrincipal user, CancellationToken ct) =>
        {
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var batch = await LoadBatchByIdAsync(conn, id, ct);
            if (batch is null)
                return Results.NotFound(new { id, error = "Không tìm thấy lô ký hàng loạt." });

            var actor = !string.IsNullOrWhiteSpace(dto?.DispatchedBy)
                ? dto!.DispatchedBy!.Trim()
                : (user.Identity?.Name ?? user.FindFirst("name")?.Value ?? user.FindFirst("email")?.Value ?? "Điều phối ký số");
            var nowIso = DateTime.UtcNow.ToString("O");

            var draftRecipients = batch.Recipients.Where(r => string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase)).ToList();
            if (draftRecipients.Count == 0)
            {
                return Results.BadRequest(new
                {
                    error = $"Lô {batch.BatchCode} không còn hồ sơ ở trạng thái Nháp (Draft) để phát hành.",
                    batchCode = batch.BatchCode,
                    status = batch.Status
                });
            }

            var beforeSnap = new Dictionary<string, object?>
            {
                ["batchStatus"] = batch.Status,
                ["sentCount"] = batch.SentCount,
                ["draftCount"] = draftRecipients.Count,
                ["dispatchedAtUtc"] = batch.DispatchedAtUtc
            };

            foreach (var r in draftRecipients)
            {
                var rBefore = new Dictionary<string, object?> { ["status"] = r.Status, ["lastSentAtUtc"] = r.LastSentAtUtc };
                r.Status = "Sent";
                r.LastSentAtUtc = nowIso;
                r.AuditEntries.Insert(0, new AuditDiffEntry
                {
                    ActionLabel = "Phát hành liên kết ký điện tử (Dispatch)",
                    Actor = actor,
                    ActorRole = "Điều phối ký số",
                    Timestamp = nowIso,
                    Note = string.IsNullOrWhiteSpace(dto?.Note) ? $"Đã gửi email ký số tới {r.Email}" : dto!.Note!.Trim(),
                    Before = rBefore,
                    After = new Dictionary<string, object?> { ["status"] = r.Status, ["lastSentAtUtc"] = r.LastSentAtUtc }
                });
                r.AuditJson = JsonSerializer.Serialize(r.AuditEntries, JsonOpts);
                await UpdateRecipientAsync(conn, r, ct);
            }

            batch.DispatchedAtUtc = nowIso;
            batch.UpdatedAtUtc = nowIso;
            RecomputeBatchMetrics(batch);

            var afterSnap = new Dictionary<string, object?>
            {
                ["batchStatus"] = batch.Status,
                ["sentCount"] = batch.SentCount,
                ["draftCount"] = batch.Recipients.Count(r => string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase)),
                ["dispatchedAtUtc"] = batch.DispatchedAtUtc
            };

            var auditEntry = new AuditDiffEntry
            {
                ActionLabel = $"Phát hành lô ký ({draftRecipients.Count} hồ sơ)",
                Actor = actor,
                ActorRole = "Điều phối ký số",
                Timestamp = nowIso,
                Note = string.IsNullOrWhiteSpace(dto?.Note) ? $"Phát hành thành công {draftRecipients.Count} phong bì ký điện tử." : dto!.Note!.Trim(),
                Before = beforeSnap,
                After = afterSnap
            };
            batch.AuditEntries.Insert(0, auditEntry);
            batch.AuditJson = JsonSerializer.Serialize(batch.AuditEntries, JsonOpts);
            await UpdateBatchOnlyAsync(conn, batch, ct);
            await SyncJobFromBatchAsync(conn, batch, dto?.ReminderIntervalHours, dto?.ExpiresAt, ct);

            return Results.Ok(new
            {
                dispatchedCount = draftRecipients.Count,
                batch = ToBatchDto(batch),
                auditEntry
            });
        });

        group.MapPost("/batches/recipients/batch-remind", async (BatchRemindRequest dto, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (dto.RecipientIds is null || dto.RecipientIds.Count == 0)
                return Results.BadRequest(new { error = "Vui lòng chọn ít nhất 1 người nhận để nhắc ký." });

            var actor = !string.IsNullOrWhiteSpace(dto.RemindedBy)
                ? dto.RemindedBy.Trim()
                : (user.Identity?.Name ?? user.FindFirst("name")?.Value ?? user.FindFirst("email")?.Value ?? "Điều phối ký số");
            var channel = string.IsNullOrWhiteSpace(dto.Channel) ? "Email + Zalo ZNS" : dto.Channel.Trim();
            var customMsg = string.IsNullOrWhiteSpace(dto.Message) ? "Nhắc hoàn tất ký điện tử hồ sơ trước hạn." : dto.Message.Trim();
            var nowIso = DateTime.UtcNow.ToString("O");

            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var batches = await LoadBatchesAsync(conn, ct);
            var recMap = new Dictionary<long, (BulkBatchRow Batch, BulkRecipientRow Recipient)>();
            foreach (var b in batches)
            {
                foreach (var r in b.Recipients)
                {
                    recMap[r.Id] = (b, r);
                }
            }

            var remindedIds = new List<long>();
            var skippedSignedCount = 0;
            var notFoundCount = 0;
            var auditEntries = new List<AuditDiffEntry>();
            var touchedBatches = new HashSet<long>();

            foreach (var rid in dto.RecipientIds.Distinct())
            {
                if (!recMap.TryGetValue(rid, out var pair))
                {
                    notFoundCount++;
                    continue;
                }

                var (batch, rec) = pair;
                if (string.Equals(rec.Status, "Signed", StringComparison.OrdinalIgnoreCase))
                {
                    skippedSignedCount++;
                    continue;
                }

                var rBefore = new Dictionary<string, object?>
                {
                    ["envelopeCode"] = rec.EnvelopeCode,
                    ["fullName"] = rec.FullName,
                    ["status"] = rec.Status,
                    ["remindCount"] = rec.RemindCount,
                    ["lastRemindedAtUtc"] = rec.LastRemindedAtUtc
                };

                rec.Status = "Reminded";
                rec.RemindCount += 1;
                rec.LastRemindedAtUtc = nowIso;
                if (string.IsNullOrWhiteSpace(rec.LastSentAtUtc)) rec.LastSentAtUtc = nowIso;

                var rAfter = new Dictionary<string, object?>
                {
                    ["envelopeCode"] = rec.EnvelopeCode,
                    ["fullName"] = rec.FullName,
                    ["status"] = rec.Status,
                    ["remindCount"] = rec.RemindCount,
                    ["lastRemindedAtUtc"] = rec.LastRemindedAtUtc
                };

                var entry = new AuditDiffEntry
                {
                    ActionLabel = $"Nhắc ký ({channel}) · {rec.FullName}",
                    Actor = actor,
                    ActorRole = "Nhân sự / Pháp chế",
                    Timestamp = nowIso,
                    Note = customMsg,
                    Before = rBefore,
                    After = rAfter
                };
                rec.AuditEntries.Insert(0, entry);
                rec.AuditJson = JsonSerializer.Serialize(rec.AuditEntries, JsonOpts);
                await UpdateRecipientAsync(conn, rec, ct);

                remindedIds.Add(rec.Id);
                auditEntries.Add(entry);
                touchedBatches.Add(batch.Id);
            }

            var updatedBatches = new List<object>();
            foreach (var bId in touchedBatches)
            {
                var b = batches.First(x => x.Id == bId);
                var bBefore = new Dictionary<string, object?>
                {
                    ["batchStatus"] = b.Status,
                    ["remindedCount"] = b.RemindedCount
                };
                RecomputeBatchMetrics(b);
                b.UpdatedAtUtc = nowIso;
                var remindedInBatch = b.Recipients.Count(r => remindedIds.Contains(r.Id));
                var bAfter = new Dictionary<string, object?>
                {
                    ["batchStatus"] = b.Status,
                    ["remindedCount"] = b.RemindedCount
                };
                b.AuditEntries.Insert(0, new AuditDiffEntry
                {
                    ActionLabel = $"Nhắc ký hàng loạt ({remindedInBatch} người nhận)",
                    Actor = actor,
                    ActorRole = "Nhân sự / Pháp chế",
                    Timestamp = nowIso,
                    Note = $"{channel}: {customMsg}",
                    Before = bBefore,
                    After = bAfter
                });
                b.AuditJson = JsonSerializer.Serialize(b.AuditEntries, JsonOpts);
                await UpdateBatchOnlyAsync(conn, b, ct);
                await SyncJobFromBatchAsync(conn, b, null, null, ct);
                updatedBatches.Add(ToBatchDto(b));
            }

            return Results.Ok(new
            {
                requested = dto.RecipientIds.Distinct().Count(),
                remindedCount = remindedIds.Count,
                skippedSignedCount,
                notFoundCount,
                remindedIds,
                auditEntries,
                batches = updatedBatches
            });
        });

        group.MapGet("/jobs", async (CancellationToken ct) =>
        {
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var jobs = await LoadJobsAsync(conn, ct);
            return Results.Ok(new
            {
                total = jobs.Count,
                items = jobs,
                workerStatus = MiniContract.Services.EnvelopeExpiryAndReminderWorker.GetSnapshot()
            });
        });

        envBulkGroup.MapGet("/jobs", async (CancellationToken ct) =>
        {
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var jobs = await LoadJobsAsync(conn, ct);
            return Results.Ok(new
            {
                total = jobs.Count,
                items = jobs,
                workerStatus = MiniContract.Services.EnvelopeExpiryAndReminderWorker.GetSnapshot()
            });
        });

        group.MapPut("/jobs/{id:long}/schedule", async (long id, UpdateJobScheduleRequest req, CancellationToken ct) =>
        {
            await using var conn = await OpenAndEnsureAsync(connectionString, ct);
            var jobs = await LoadJobsAsync(conn, ct);
            var job = jobs.FirstOrDefault(j => j.Id == id);
            if (job is null) return Results.NotFound(new { error = "Không tìm thấy BulkEnvelopeJob." });

            if (req.ReminderIntervalHours is 24 or 72)
                job.ReminderIntervalHours = req.ReminderIntervalHours.Value;
            if (!string.IsNullOrWhiteSpace(req.ExpiresAt) && DateTime.TryParse(req.ExpiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var parsedExp))
                job.ExpiresAt = parsedExp.ToString("O");
            if (req.AutoExpireEnabled.HasValue)
                job.AutoExpireEnabled = req.AutoExpireEnabled.Value;
            job.NextReminderAtUtc = DateTime.UtcNow.AddHours(job.ReminderIntervalHours).ToString("O");
            job.UpdatedAtUtc = DateTime.UtcNow.ToString("O");

            await UpdateJobAsync(conn, job, ct);
            return Results.Ok(new { ok = true, job });
        });

        group.MapPost("/jobs/run-worker-cycle", async (RunWorkerCycleRequest? req, IServiceProvider sp, CancellationToken ct) =>
        {
            DateTime? simNow = null;
            if (!string.IsNullOrWhiteSpace(req?.SimulatedUtcNow)
                && DateTime.TryParse(req!.SimulatedUtcNow, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var dt))
            {
                simNow = dt;
            }
            var result = await MiniContract.Services.EnvelopeExpiryAndReminderWorker.ExecuteSweepAsync(connectionString, sp, simNow, ct);
            return Results.Ok(result);
        });
    }

    private static (List<ParsedCsvRecipient> Valid, int DuplicateSkipped, int InvalidSkipped, List<string> SkippedDetails) ParseAndDeduplicateCsv(string csvText)
    {
        var valid = new List<ParsedCsvRecipient>();
        var skipped = new List<string>();
        var dupCount = 0;
        var invalidCount = 0;
        var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var cleanText = csvText.TrimStart('\uFEFF');
        var lines = cleanText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            var rawLine = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(rawLine)) continue;

            var delim = DetectDelimiter(rawLine);
            var cols = SplitCsvLine(rawLine, delim);

            // Skip header row if detected
            if (i == 0 && cols.Count >= 2 &&
                (cols[0].Contains("FullName", StringComparison.OrdinalIgnoreCase)
                 || cols[0].Contains("Họ tên", StringComparison.OrdinalIgnoreCase)
                 || cols[1].Contains("Email", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (cols.Count < 3)
            {
                invalidCount++;
                skipped.Add($"Dòng {i + 1}: Thiếu cột dữ liệu bắt buộc (cần tối thiểu FullName,Email,TaxOrCccd).");
                continue;
            }

            var fullName = cols[0].Trim();
            var email = cols[1].Trim().ToLowerInvariant();
            var taxOrCccd = cols[2].Trim().ToUpperInvariant();
            var position = cols.Count >= 4 && !string.IsNullOrWhiteSpace(cols[3]) ? cols[3].Trim() : "Chuyên viên";
            var salaryRaw = cols.Count >= 5 ? cols[4].Trim() : "0";

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                invalidCount++;
                skipped.Add($"Dòng {i + 1}: Họ tên hoặc Email không hợp lệ ('{fullName}' / '{email}').");
                continue;
            }

            var normSalaryStr = new string(salaryRaw.Where(c => char.IsDigit(c) || c == '.').ToArray());
            decimal.TryParse(normSalaryStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var salaryVnd);

            var dupEmail = !seenEmails.Add(email);
            var dupId = !string.IsNullOrWhiteSpace(taxOrCccd) && !seenIds.Add(taxOrCccd);
            if (dupEmail || dupId)
            {
                dupCount++;
                skipped.Add($"Dòng {i + 1}: Trùng lặp Email/CCCD ({email} / {taxOrCccd}) — đã loại tự động.");
                continue;
            }

            valid.Add(new ParsedCsvRecipient(fullName, email, string.IsNullOrWhiteSpace(taxOrCccd) ? $"CCCD-{i + 1:D4}" : taxOrCccd, position, salaryVnd));
        }

        return (valid, dupCount, invalidCount, skipped);
    }

    private static char DetectDelimiter(string line)
    {
        if (line.Contains('\t')) return '\t';
        var semi = line.Count(c => c == ';');
        var comma = line.Count(c => c == ',');
        return semi > comma ? ';' : ',';
    }

    private static List<string> SplitCsvLine(string line, char delimiter)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == delimiter && !inQuotes)
            {
                result.Add(sb.ToString().Trim());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }
        result.Add(sb.ToString().Trim());
        return result;
    }

    internal static void RecomputeBatchMetrics(BulkBatchRow b)
    {
        b.TotalRecipients = b.Recipients.Count;
        b.SentCount = b.Recipients.Count(r => string.Equals(r.Status, "Sent", StringComparison.OrdinalIgnoreCase));
        b.OpenedCount = b.Recipients.Count(r => string.Equals(r.Status, "Opened", StringComparison.OrdinalIgnoreCase));
        b.SignedCount = b.Recipients.Count(r => string.Equals(r.Status, "Signed", StringComparison.OrdinalIgnoreCase));
        b.RemindedCount = b.Recipients.Count(r => string.Equals(r.Status, "Reminded", StringComparison.OrdinalIgnoreCase));
        b.TotalValueVnd = b.Recipients.Sum(r => r.SalaryVnd);

        var draftCount = b.Recipients.Count(r => string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase));
        var expiredCount = b.Recipients.Count(r => string.Equals(r.Status, "Expired", StringComparison.OrdinalIgnoreCase));
        if (b.TotalRecipients > 0 && b.SignedCount == b.TotalRecipients)
            b.Status = "Completed";
        else if (b.TotalRecipients > 0 && expiredCount > 0 && (b.SignedCount + expiredCount) == b.TotalRecipients)
            b.Status = "Expired";
        else if (draftCount == b.TotalRecipients)
            b.Status = "Draft";
        else if (b.SignedCount > 0 || b.OpenedCount > 0 || b.RemindedCount > 0)
            b.Status = "InProgress";
        else
            b.Status = "Dispatched";
    }

    private static dynamic ToBatchDto(BulkBatchRow b) => new
    {
        id = b.Id,
        batchCode = b.BatchCode,
        title = b.Title,
        templateCode = b.TemplateCode,
        category = b.Category,
        status = b.Status,
        totalRecipients = b.TotalRecipients,
        draftCount = b.Recipients.Count(r => string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase)),
        sentCount = b.SentCount,
        openedCount = b.OpenedCount,
        signedCount = b.SignedCount,
        remindedCount = b.RemindedCount,
        unsignedCount = b.TotalRecipients - b.SignedCount,
        completionRatePct = b.TotalRecipients == 0 ? 0.0 : Math.Round(b.SignedCount * 100.0 / b.TotalRecipients, 1),
        totalValueVnd = b.TotalValueVnd,
        createdBy = b.CreatedBy,
        dispatchedAtUtc = b.DispatchedAtUtc,
        updatedAtUtc = b.UpdatedAtUtc,
        createdAtUtc = b.CreatedAtUtc,
        recipients = b.Recipients.Select(r => ToRecipientDto(r, b)).ToList(),
        auditEntries = b.AuditEntries
    };

    private static dynamic ToRecipientDto(BulkRecipientRow r, BulkBatchRow b) => new
    {
        id = r.Id,
        batchId = r.BatchId,
        batchCode = b.BatchCode,
        batchTitle = b.Title,
        category = b.Category,
        envelopeCode = r.EnvelopeCode,
        fullName = r.FullName,
        email = r.Email,
        taxOrCccd = r.TaxOrCccd,
        position = r.Position,
        salaryVnd = r.SalaryVnd,
        status = r.Status,
        remindCount = r.RemindCount,
        lastSentAtUtc = r.LastSentAtUtc,
        lastRemindedAtUtc = r.LastRemindedAtUtc,
        signedAtUtc = r.SignedAtUtc,
        mergedSummary = r.MergedSummary,
        auditEntries = r.AuditEntries
    };

    internal static async Task<DbConnection> OpenAndEnsureAsync(string connectionString, CancellationToken ct)
    {
        var isPg = DbUtil.IsPostgres(connectionString);
        DbConnection conn = isPg
            ? new NpgsqlConnection(DbUtil.ToNpgsql(connectionString))
            : new SqliteConnection(connectionString);
        await conn.OpenAsync(ct);

        if (!InitializedConnections.ContainsKey(connectionString))
        {
            await InitGate.WaitAsync(ct);
            try
            {
                if (!InitializedConnections.ContainsKey(connectionString))
                {
                    await EnsureSchemaAndSeedAsync(conn, isPg, ct);
                    InitializedConnections[connectionString] = 1;
                }
            }
            finally
            {
                InitGate.Release();
            }
        }
        return conn;
    }

    private static async Task EnsureSchemaAndSeedAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        var idCol = isPg ? "BIGSERIAL PRIMARY KEY" : "INTEGER PRIMARY KEY AUTOINCREMENT";
        var ddl = $@"
CREATE TABLE IF NOT EXISTS CtrBulkBatches (
    Id {idCol},
    BatchCode TEXT NOT NULL UNIQUE,
    Title TEXT NOT NULL,
    TemplateCode TEXT NOT NULL,
    Category TEXT NOT NULL,
    Status TEXT NOT NULL,
    TotalRecipients INTEGER NOT NULL DEFAULT 0,
    SentCount INTEGER NOT NULL DEFAULT 0,
    OpenedCount INTEGER NOT NULL DEFAULT 0,
    SignedCount INTEGER NOT NULL DEFAULT 0,
    RemindedCount INTEGER NOT NULL DEFAULT 0,
    TotalValueVnd DOUBLE PRECISION NOT NULL DEFAULT 0,
    CreatedBy TEXT NOT NULL DEFAULT '',
    DispatchedAtUtc TEXT NOT NULL DEFAULT '',
    AuditJson TEXT NOT NULL DEFAULT '[]',
    UpdatedAtUtc TEXT NOT NULL,
    CreatedAtUtc TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS CtrBulkRecipients (
    Id {idCol},
    BatchId BIGINT NOT NULL,
    EnvelopeCode TEXT NOT NULL,
    FullName TEXT NOT NULL,
    Email TEXT NOT NULL,
    TaxOrCccd TEXT NOT NULL,
    Position TEXT NOT NULL,
    SalaryVnd DOUBLE PRECISION NOT NULL DEFAULT 0,
    Status TEXT NOT NULL,
    RemindCount INTEGER NOT NULL DEFAULT 0,
    LastSentAtUtc TEXT NOT NULL DEFAULT '',
    LastRemindedAtUtc TEXT NOT NULL DEFAULT '',
    SignedAtUtc TEXT NOT NULL DEFAULT '',
    MergedSummary TEXT NOT NULL DEFAULT '',
    AuditJson TEXT NOT NULL DEFAULT '[]'
);
CREATE INDEX IF NOT EXISTS IX_CtrBulkRecipients_BatchId ON CtrBulkRecipients (BatchId);
CREATE TABLE IF NOT EXISTS CtrBulkEnvelopeJobs (
    Id {idCol},
    BatchId BIGINT NOT NULL UNIQUE,
    BatchCode TEXT NOT NULL,
    TemplateId TEXT NOT NULL,
    TotalRows INTEGER NOT NULL DEFAULT 0,
    SentCount INTEGER NOT NULL DEFAULT 0,
    SignedCount INTEGER NOT NULL DEFAULT 0,
    FailedCount INTEGER NOT NULL DEFAULT 0,
    ReminderIntervalHours INTEGER NOT NULL DEFAULT 24,
    ExpiresAt TEXT NOT NULL DEFAULT '',
    NextReminderAtUtc TEXT NOT NULL DEFAULT '',
    LastRunAtUtc TEXT NOT NULL DEFAULT '',
    AutoExpireEnabled INTEGER NOT NULL DEFAULT 1,
    Status TEXT NOT NULL DEFAULT 'Queued',
    CreatedAtUtc TEXT NOT NULL DEFAULT '',
    UpdatedAtUtc TEXT NOT NULL DEFAULT ''
);";

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        long existingCount;
        await using (var countCmd = conn.CreateCommand())
        {
            countCmd.CommandText = "SELECT COUNT(1) FROM CtrBulkBatches;";
            existingCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct));
        }

        if (existingCount > 0)
        {
            await BackfillMissingJobsAsync(conn, isPg, ct);
            return;
        }

        var now = DateTime.UtcNow;
        var seedBatches = new List<(string Code, string Title, string Tpl, string Cat, string By, List<(string Name, string Email, string IdNo, string Pos, decimal Sal, string Status, int Reminds)> Recs)>
        {
            (
                "BLK-2026-001", "Gia hạn 120 HĐLĐ năm 2026", "HDLD-2026-STD", "HĐLĐ", "Nguyễn Thị Lan (HR Manager)",
                [
                    ("Trần Minh Tuấn", "tuan.tm@vinacore.vn", "001092004512", "Kỹ sư Phần mềm Cao cấp", 38_000_000m, "Signed", 0),
                    ("Lê Thị Hồng Nhung", "nhung.lth@vinacore.vn", "001194012345", "Chuyên viên Kế toán Tổng hợp", 24_500_000m, "Signed", 0),
                    ("Phạm Quốc Khánh", "khanh.pq@vinacore.vn", "036091008721", "Trưởng nhóm Kinh doanh B2B", 35_000_000m, "Opened", 0),
                    ("Vũ Hoàng Nam", "nam.vh@vinacore.vn", "031095003219", "Chuyên viên Triển khai ERP", 27_000_000m, "Sent", 0),
                    ("Đỗ Thu Trang", "trang.dt@vinacore.vn", "001196009811", "Chuyên viên Pháp chế", 29_000_000m, "Reminded", 1),
                ]
            ),
            (
                "BLK-2026-002", "Phụ lục điều chỉnh lương Q1", "PL-LUONG-Q1-2026", "Phụ lục lương", "Hoàng Văn Dũng (C&B Lead)",
                [
                    ("Nguyễn Hải Đăng", "dang.nh@vinacore.vn", "079090005412", "Kiến trúc sư Giải pháp", 52_000_000m, "Signed", 0),
                    ("Bùi Thị Mai Anh", "anh.btm@vinacore.vn", "079193006789", "Quản lý Sản phẩm", 44_000_000m, "Opened", 0),
                    ("Đặng Hữu Phước", "phuoc.dh@vinacore.vn", "048094002110", "Kỹ sư DevOps", 39_500_000m, "Sent", 0),
                    ("Ngô Thanh Thảo", "thao.nt@vinacore.vn", "048197001928", "Chuyên viên QA Automation", 26_000_000m, "Reminded", 2),
                ]
            ),
            (
                "BLK-2026-003", "Thỏa thuận bảo mật NDA 85 nhân sự", "NDA-2026-SEC", "NDA", "Trần Thu Hà (Trưởng Pháp chế)",
                [
                    ("Phan Đức Thịnh", "thinh.pd@vinacore.vn", "038092007651", "Chuyên gia An ninh mạng", 46_000_000m, "Signed", 0),
                    ("Lý Ngọc Bích", "bich.ln@vinacore.vn", "079195004321", "Phân tích Dữ liệu BI", 31_000_000m, "Signed", 0),
                    ("Trịnh Công Sơn", "son.tc@vinacore.vn", "001089003344", "Quản trị Cơ sở dữ liệu", 41_000_000m, "Opened", 0),
                    ("Mai Phương Linh", "linh.mp@vinacore.vn", "024198005566", "Thiết kế UI/UX", 28_000_000m, "Draft", 0),
                ]
            ),
            (
                "BLK-2026-004", "Hợp đồng đại lý 2026", "HDDL-2026-PRO", "HĐ Đại lý", "Lê Quang Vinh (Giám đốc Kênh)",
                [
                    ("Công ty CP Thương mại An Phát", "director@anphat-dealer.vn", "0108945123", "Đại lý Cấp 1 - Miền Bắc", 1_200_000_000m, "Draft", 0),
                    ("Công ty TNHH Ô tô Nam Sài Gòn", "legal@namsaigon-auto.vn", "0314567890", "Đại lý Cấp 1 - Miền Nam", 1_500_000_000m, "Draft", 0),
                    ("Công ty CP Dịch vụ Miền Trung", "hd@mientrung-corp.vn", "0401987654", "Đại lý Cấp 2 - Miền Trung", 850_000_000m, "Draft", 0),
                ]
            )
        };

        for (var i = 0; i < seedBatches.Count; i++)
        {
            var sb = seedBatches[i];
            var createdTs = now.AddDays(-(seedBatches.Count - i) * 2).ToString("O");
            var batch = new BulkBatchRow
            {
                BatchCode = sb.Code,
                Title = sb.Title,
                TemplateCode = sb.Tpl,
                Category = sb.Cat,
                CreatedBy = sb.By,
                CreatedAtUtc = createdTs,
                UpdatedAtUtc = createdTs,
                DispatchedAtUtc = sb.Recs.Any(r => r.Status != "Draft") ? now.AddDays(-(seedBatches.Count - i)).ToString("O") : "",
                Recipients = []
            };

            for (var j = 0; j < sb.Recs.Count; j++)
            {
                var r = sb.Recs[j];
                var envCode = $"{sb.Code}-{(j + 1):D4}";
                var summary = $"Trộn {sb.Tpl}: {r.Name} · {r.Pos} · {r.Sal:N0} đ";
                batch.Recipients.Add(new BulkRecipientRow
                {
                    EnvelopeCode = envCode,
                    FullName = r.Name,
                    Email = r.Email,
                    TaxOrCccd = r.IdNo,
                    Position = r.Pos,
                    SalaryVnd = r.Sal,
                    Status = r.Status,
                    RemindCount = r.Reminds,
                    LastSentAtUtc = r.Status == "Draft" ? "" : now.AddDays(-1).ToString("O"),
                    LastRemindedAtUtc = r.Reminds > 0 ? now.AddHours(-6).ToString("O") : "",
                    SignedAtUtc = r.Status == "Signed" ? now.AddHours(-12).ToString("O") : "",
                    MergedSummary = summary,
                    AuditEntries =
                    [
                        new AuditDiffEntry
                        {
                            ActionLabel = r.Status == "Draft" ? "Khởi tạo từ Mail-Merge" : $"Trạng thái hiện tại: {r.Status}",
                            Actor = sb.By,
                            ActorRole = "Quản trị Lô ký",
                            Timestamp = createdTs,
                            Note = summary,
                            Before = new Dictionary<string, object?> { ["status"] = "Draft" },
                            After = new Dictionary<string, object?> { ["status"] = r.Status, ["remindCount"] = r.Reminds }
                        }
                    ]
                });
            }

            RecomputeBatchMetrics(batch);
            batch.AuditEntries =
            [
                new AuditDiffEntry
                {
                    ActionLabel = "Khởi tạo Lô ký Mail-Merge",
                    Actor = sb.By,
                    ActorRole = "Pháp chế / Nhân sự",
                    Timestamp = createdTs,
                    Note = $"{batch.Title} ({batch.TotalRecipients} hồ sơ)",
                    Before = new Dictionary<string, object?> { ["batchStatus"] = "None", ["totalRecipients"] = 0 },
                    After = new Dictionary<string, object?> { ["batchStatus"] = batch.Status, ["totalRecipients"] = batch.TotalRecipients, ["signedCount"] = batch.SignedCount }
                }
            ];
            batch.AuditJson = JsonSerializer.Serialize(batch.AuditEntries, JsonOpts);

            var batchId = await InsertBatchWithRecipientsAsync(conn, isPg, batch, ct);
            var reminderHours = i % 2 == 0 ? 24 : 72;
            var job = BuildJobFromBatch(batchId, batch, reminderHours, now.AddDays(7 + i).ToString("O"));
            await InsertJobAsync(conn, isPg, job, ct);
        }
    }

    private static string ResolveExpiresAtIso(string? requested, int defaultDays)
    {
        if (!string.IsNullOrWhiteSpace(requested)
            && DateTime.TryParse(requested, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            return parsed.ToString("O");
        }
        return DateTime.UtcNow.AddDays(Math.Clamp(defaultDays, 1, 365)).ToString("O");
    }

    private static BulkEnvelopeJobDto BuildJobFromBatch(long batchId, BulkBatchRow batch, int reminderIntervalHours, string expiresAtIso)
    {
        var now = DateTime.UtcNow;
        var sentOrProgressed = batch.Recipients.Count(r => !string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase));
        var expiredCount = batch.Recipients.Count(r => string.Equals(r.Status, "Expired", StringComparison.OrdinalIgnoreCase));
        var jobStatus = batch.Status switch
        {
            "Completed" => "Completed",
            "Expired" => "Expired",
            "Draft" => "Queued",
            "InProgress" when batch.RemindedCount > 0 => "Reminding",
            _ => "Running"
        };
        return new BulkEnvelopeJobDto
        {
            BatchId = batchId,
            BatchCode = batch.BatchCode,
            TemplateId = batch.TemplateCode,
            TotalRows = batch.TotalRecipients,
            SentCount = sentOrProgressed,
            SignedCount = batch.SignedCount,
            FailedCount = expiredCount,
            ReminderIntervalHours = reminderIntervalHours is 24 or 72 ? reminderIntervalHours : 24,
            ExpiresAt = expiresAtIso,
            NextReminderAtUtc = now.AddHours(reminderIntervalHours is 24 or 72 ? reminderIntervalHours : 24).ToString("O"),
            LastRunAtUtc = sentOrProgressed > 0 ? now.ToString("O") : "",
            AutoExpireEnabled = true,
            Status = jobStatus,
            CreatedAtUtc = string.IsNullOrWhiteSpace(batch.CreatedAtUtc) ? now.ToString("O") : batch.CreatedAtUtc,
            UpdatedAtUtc = now.ToString("O")
        };
    }

    private static async Task BackfillMissingJobsAsync(DbConnection conn, bool isPg, CancellationToken ct)
    {
        var batches = await LoadBatchesAsync(conn, ct);
        var jobs = await LoadJobsAsync(conn, ct);
        var existingBatchIds = jobs.Select(j => j.BatchId).ToHashSet();
        var now = DateTime.UtcNow;
        for (var i = 0; i < batches.Count; i++)
        {
            var b = batches[i];
            if (existingBatchIds.Contains(b.Id)) continue;
            var job = BuildJobFromBatch(b.Id, b, i % 2 == 0 ? 24 : 72, now.AddDays(7).ToString("O"));
            await InsertJobAsync(conn, isPg, job, ct);
        }
    }

    private static async Task InsertJobAsync(DbConnection conn, bool isPg, BulkEnvelopeJobDto j, CancellationToken ct)
    {
        var sql = isPg
            ? @"INSERT INTO CtrBulkEnvelopeJobs (BatchId, BatchCode, TemplateId, TotalRows, SentCount, SignedCount, FailedCount, ReminderIntervalHours, ExpiresAt, NextReminderAtUtc, LastRunAtUtc, AutoExpireEnabled, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@bid, @code, @tpl, @tot, @sent, @signed, @fail, @rih, @exp, @next, @last, @auto, @st, @cre, @upd) RETURNING Id;"
            : @"INSERT INTO CtrBulkEnvelopeJobs (BatchId, BatchCode, TemplateId, TotalRows, SentCount, SignedCount, FailedCount, ReminderIntervalHours, ExpiresAt, NextReminderAtUtc, LastRunAtUtc, AutoExpireEnabled, Status, CreatedAtUtc, UpdatedAtUtc)
VALUES (@bid, @code, @tpl, @tot, @sent, @signed, @fail, @rih, @exp, @next, @last, @auto, @st, @cre, @upd); SELECT last_insert_rowid();";

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@bid", j.BatchId);
        AddParam(cmd, "@code", j.BatchCode);
        AddParam(cmd, "@tpl", j.TemplateId);
        AddParam(cmd, "@tot", j.TotalRows);
        AddParam(cmd, "@sent", j.SentCount);
        AddParam(cmd, "@signed", j.SignedCount);
        AddParam(cmd, "@fail", j.FailedCount);
        AddParam(cmd, "@rih", j.ReminderIntervalHours);
        AddParam(cmd, "@exp", j.ExpiresAt);
        AddParam(cmd, "@next", j.NextReminderAtUtc);
        AddParam(cmd, "@last", j.LastRunAtUtc);
        AddParam(cmd, "@auto", j.AutoExpireEnabled ? 1 : 0);
        AddParam(cmd, "@st", j.Status);
        AddParam(cmd, "@cre", j.CreatedAtUtc);
        AddParam(cmd, "@upd", j.UpdatedAtUtc);
        j.Id = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    internal static async Task<List<BulkEnvelopeJobDto>> LoadJobsAsync(DbConnection conn, CancellationToken ct)
    {
        var list = new List<BulkEnvelopeJobDto>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"SELECT Id, BatchId, BatchCode, TemplateId, TotalRows, SentCount, SignedCount, FailedCount, ReminderIntervalHours, ExpiresAt, NextReminderAtUtc, LastRunAtUtc, AutoExpireEnabled, Status, CreatedAtUtc, UpdatedAtUtc
FROM CtrBulkEnvelopeJobs ORDER BY Id DESC;";
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new BulkEnvelopeJobDto
            {
                Id = r.GetInt64(0),
                BatchId = r.GetInt64(1),
                BatchCode = r.GetString(2),
                TemplateId = r.GetString(3),
                TotalRows = r.GetInt32(4),
                SentCount = r.GetInt32(5),
                SignedCount = r.GetInt32(6),
                FailedCount = r.GetInt32(7),
                ReminderIntervalHours = r.GetInt32(8),
                ExpiresAt = r.IsDBNull(9) ? "" : r.GetString(9),
                NextReminderAtUtc = r.IsDBNull(10) ? "" : r.GetString(10),
                LastRunAtUtc = r.IsDBNull(11) ? "" : r.GetString(11),
                AutoExpireEnabled = Convert.ToInt32(r.GetValue(12), CultureInfo.InvariantCulture) != 0,
                Status = r.GetString(13),
                CreatedAtUtc = r.IsDBNull(14) ? "" : r.GetString(14),
                UpdatedAtUtc = r.IsDBNull(15) ? "" : r.GetString(15)
            });
        }
        return list;
    }

    internal static async Task UpdateJobAsync(DbConnection conn, BulkEnvelopeJobDto j, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE CtrBulkEnvelopeJobs
SET TotalRows = @tot, SentCount = @sent, SignedCount = @signed, FailedCount = @fail,
    ReminderIntervalHours = @rih, ExpiresAt = @exp, NextReminderAtUtc = @next, LastRunAtUtc = @last,
    AutoExpireEnabled = @auto, Status = @st, UpdatedAtUtc = @upd
WHERE Id = @id;";
        AddParam(cmd, "@tot", j.TotalRows);
        AddParam(cmd, "@sent", j.SentCount);
        AddParam(cmd, "@signed", j.SignedCount);
        AddParam(cmd, "@fail", j.FailedCount);
        AddParam(cmd, "@rih", j.ReminderIntervalHours);
        AddParam(cmd, "@exp", j.ExpiresAt);
        AddParam(cmd, "@next", j.NextReminderAtUtc);
        AddParam(cmd, "@last", j.LastRunAtUtc);
        AddParam(cmd, "@auto", j.AutoExpireEnabled ? 1 : 0);
        AddParam(cmd, "@st", j.Status);
        AddParam(cmd, "@upd", j.UpdatedAtUtc);
        AddParam(cmd, "@id", j.Id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task SyncJobFromBatchAsync(DbConnection conn, BulkBatchRow batch, int? reminderHoursOverride, string? expiresAtOverride, CancellationToken ct)
    {
        var jobs = await LoadJobsAsync(conn, ct);
        var job = jobs.FirstOrDefault(j => j.BatchId == batch.Id);
        if (job is null) return;

        if (reminderHoursOverride is 24 or 72) job.ReminderIntervalHours = reminderHoursOverride.Value;
        if (!string.IsNullOrWhiteSpace(expiresAtOverride)
            && DateTime.TryParse(expiresAtOverride, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var parsedExp))
            job.ExpiresAt = parsedExp.ToString("O");

        job.TotalRows = batch.TotalRecipients;
        job.SentCount = batch.Recipients.Count(r => !string.Equals(r.Status, "Draft", StringComparison.OrdinalIgnoreCase));
        job.SignedCount = batch.SignedCount;
        job.FailedCount = batch.Recipients.Count(r => string.Equals(r.Status, "Expired", StringComparison.OrdinalIgnoreCase));
        job.Status = batch.Status switch
        {
            "Completed" => "Completed",
            "Expired" => "Expired",
            "Draft" => "Queued",
            "InProgress" when batch.RemindedCount > 0 => "Reminding",
            _ => "Running"
        };
        job.UpdatedAtUtc = DateTime.UtcNow.ToString("O");
        await UpdateJobAsync(conn, job, ct);
    }

    private static async Task<long> NextBatchSequenceAsync(DbConnection conn, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM CtrBulkBatches;";
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) + 1;
    }

    private static async Task<long> InsertBatchWithRecipientsAsync(DbConnection conn, bool isPg, BulkBatchRow b, CancellationToken ct)
    {
        var insertBatchSql = isPg
            ? @"INSERT INTO CtrBulkBatches (BatchCode, Title, TemplateCode, Category, Status, TotalRecipients, SentCount, OpenedCount, SignedCount, RemindedCount, TotalValueVnd, CreatedBy, DispatchedAtUtc, AuditJson, UpdatedAtUtc, CreatedAtUtc)
VALUES (@code, @title, @tpl, @cat, @status, @tot, @sent, @open, @signed, @rem, @val, @by, @disp, @audit, @upd, @cre) RETURNING Id;"
            : @"INSERT INTO CtrBulkBatches (BatchCode, Title, TemplateCode, Category, Status, TotalRecipients, SentCount, OpenedCount, SignedCount, RemindedCount, TotalValueVnd, CreatedBy, DispatchedAtUtc, AuditJson, UpdatedAtUtc, CreatedAtUtc)
VALUES (@code, @title, @tpl, @cat, @status, @tot, @sent, @open, @signed, @rem, @val, @by, @disp, @audit, @upd, @cre); SELECT last_insert_rowid();";

        long batchId;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = insertBatchSql;
            AddParam(cmd, "@code", b.BatchCode);
            AddParam(cmd, "@title", b.Title);
            AddParam(cmd, "@tpl", b.TemplateCode);
            AddParam(cmd, "@cat", b.Category);
            AddParam(cmd, "@status", b.Status);
            AddParam(cmd, "@tot", b.TotalRecipients);
            AddParam(cmd, "@sent", b.SentCount);
            AddParam(cmd, "@open", b.OpenedCount);
            AddParam(cmd, "@signed", b.SignedCount);
            AddParam(cmd, "@rem", b.RemindedCount);
            AddParam(cmd, "@val", Convert.ToDouble(b.TotalValueVnd));
            AddParam(cmd, "@by", b.CreatedBy);
            AddParam(cmd, "@disp", b.DispatchedAtUtc);
            AddParam(cmd, "@audit", b.AuditJson);
            AddParam(cmd, "@upd", b.UpdatedAtUtc);
            AddParam(cmd, "@cre", b.CreatedAtUtc);
            batchId = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
        }

        foreach (var r in b.Recipients)
        {
            r.BatchId = batchId;
            r.AuditJson = JsonSerializer.Serialize(r.AuditEntries, JsonOpts);
            await using var rCmd = conn.CreateCommand();
            rCmd.CommandText = @"INSERT INTO CtrBulkRecipients (BatchId, EnvelopeCode, FullName, Email, TaxOrCccd, Position, SalaryVnd, Status, RemindCount, LastSentAtUtc, LastRemindedAtUtc, SignedAtUtc, MergedSummary, AuditJson)
VALUES (@bid, @env, @name, @email, @idNo, @pos, @sal, @st, @rc, @ls, @lr, @sg, @ms, @au);";
            AddParam(rCmd, "@bid", batchId);
            AddParam(rCmd, "@env", r.EnvelopeCode);
            AddParam(rCmd, "@name", r.FullName);
            AddParam(rCmd, "@email", r.Email);
            AddParam(rCmd, "@idNo", r.TaxOrCccd);
            AddParam(rCmd, "@pos", r.Position);
            AddParam(rCmd, "@sal", Convert.ToDouble(r.SalaryVnd));
            AddParam(rCmd, "@st", r.Status);
            AddParam(rCmd, "@rc", r.RemindCount);
            AddParam(rCmd, "@ls", r.LastSentAtUtc);
            AddParam(rCmd, "@lr", r.LastRemindedAtUtc);
            AddParam(rCmd, "@sg", r.SignedAtUtc);
            AddParam(rCmd, "@ms", r.MergedSummary);
            AddParam(rCmd, "@au", r.AuditJson);
            await rCmd.ExecuteNonQueryAsync(ct);
        }

        return batchId;
    }

    internal static async Task<List<BulkBatchRow>> LoadBatchesAsync(DbConnection conn, CancellationToken ct)
    {
        var list = new List<BulkBatchRow>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"SELECT Id, BatchCode, Title, TemplateCode, Category, Status, TotalRecipients, SentCount, OpenedCount, SignedCount, RemindedCount, TotalValueVnd, CreatedBy, DispatchedAtUtc, AuditJson, UpdatedAtUtc, CreatedAtUtc
FROM CtrBulkBatches ORDER BY Id DESC;";
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) list.Add(ReadBatch(r));
        }

        if (list.Count == 0) return list;

        var byId = list.ToDictionary(x => x.Id);
        await using (var rCmd = conn.CreateCommand())
        {
            rCmd.CommandText = @"SELECT Id, BatchId, EnvelopeCode, FullName, Email, TaxOrCccd, Position, SalaryVnd, Status, RemindCount, LastSentAtUtc, LastRemindedAtUtc, SignedAtUtc, MergedSummary, AuditJson
FROM CtrBulkRecipients ORDER BY Id ASC;";
            await using var r = await rCmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                var rec = ReadRecipient(r);
                if (byId.TryGetValue(rec.BatchId, out var parent))
                {
                    parent.Recipients.Add(rec);
                }
            }
        }

        return list;
    }

    private static async Task<BulkBatchRow?> LoadBatchByIdAsync(DbConnection conn, long id, CancellationToken ct)
    {
        BulkBatchRow? batch = null;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = @"SELECT Id, BatchCode, Title, TemplateCode, Category, Status, TotalRecipients, SentCount, OpenedCount, SignedCount, RemindedCount, TotalValueVnd, CreatedBy, DispatchedAtUtc, AuditJson, UpdatedAtUtc, CreatedAtUtc
FROM CtrBulkBatches WHERE Id = @id;";
            AddParam(cmd, "@id", id);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct)) batch = ReadBatch(r);
        }

        if (batch is null) return null;

        await using (var rCmd = conn.CreateCommand())
        {
            rCmd.CommandText = @"SELECT Id, BatchId, EnvelopeCode, FullName, Email, TaxOrCccd, Position, SalaryVnd, Status, RemindCount, LastSentAtUtc, LastRemindedAtUtc, SignedAtUtc, MergedSummary, AuditJson
FROM CtrBulkRecipients WHERE BatchId = @id ORDER BY Id ASC;";
            AddParam(rCmd, "@id", id);
            await using var r = await rCmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) batch.Recipients.Add(ReadRecipient(r));
        }

        return batch;
    }

    internal static async Task UpdateRecipientAsync(DbConnection conn, BulkRecipientRow r, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE CtrBulkRecipients
SET Status = @st, RemindCount = @rc, LastSentAtUtc = @ls, LastRemindedAtUtc = @lr, SignedAtUtc = @sg, AuditJson = @au
WHERE Id = @id;";
        AddParam(cmd, "@st", r.Status);
        AddParam(cmd, "@rc", r.RemindCount);
        AddParam(cmd, "@ls", r.LastSentAtUtc);
        AddParam(cmd, "@lr", r.LastRemindedAtUtc);
        AddParam(cmd, "@sg", r.SignedAtUtc);
        AddParam(cmd, "@au", r.AuditJson);
        AddParam(cmd, "@id", r.Id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    internal static async Task UpdateBatchOnlyAsync(DbConnection conn, BulkBatchRow b, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"UPDATE CtrBulkBatches
SET Status = @status, TotalRecipients = @tot, SentCount = @sent, OpenedCount = @open, SignedCount = @signed,
    RemindedCount = @rem, TotalValueVnd = @val, DispatchedAtUtc = @disp, AuditJson = @audit, UpdatedAtUtc = @upd
WHERE Id = @id;";
        AddParam(cmd, "@status", b.Status);
        AddParam(cmd, "@tot", b.TotalRecipients);
        AddParam(cmd, "@sent", b.SentCount);
        AddParam(cmd, "@open", b.OpenedCount);
        AddParam(cmd, "@signed", b.SignedCount);
        AddParam(cmd, "@rem", b.RemindedCount);
        AddParam(cmd, "@val", Convert.ToDouble(b.TotalValueVnd));
        AddParam(cmd, "@disp", b.DispatchedAtUtc);
        AddParam(cmd, "@audit", b.AuditJson);
        AddParam(cmd, "@upd", b.UpdatedAtUtc);
        AddParam(cmd, "@id", b.Id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static BulkBatchRow ReadBatch(DbDataReader r)
    {
        var auditJson = r.IsDBNull(14) ? "[]" : r.GetString(14);
        List<AuditDiffEntry> audits;
        try { audits = JsonSerializer.Deserialize<List<AuditDiffEntry>>(auditJson, JsonOpts) ?? []; }
        catch { audits = []; }

        return new BulkBatchRow
        {
            Id = r.GetInt64(0),
            BatchCode = r.GetString(1),
            Title = r.GetString(2),
            TemplateCode = r.GetString(3),
            Category = r.GetString(4),
            Status = r.GetString(5),
            TotalRecipients = r.GetInt32(6),
            SentCount = r.GetInt32(7),
            OpenedCount = r.GetInt32(8),
            SignedCount = r.GetInt32(9),
            RemindedCount = r.GetInt32(10),
            TotalValueVnd = Convert.ToDecimal(r.GetDouble(11)),
            CreatedBy = r.IsDBNull(12) ? "" : r.GetString(12),
            DispatchedAtUtc = r.IsDBNull(13) ? "" : r.GetString(13),
            AuditJson = auditJson,
            UpdatedAtUtc = r.GetString(15),
            CreatedAtUtc = r.GetString(16),
            AuditEntries = audits
        };
    }

    private static BulkRecipientRow ReadRecipient(DbDataReader r)
    {
        var auditJson = r.IsDBNull(14) ? "[]" : r.GetString(14);
        List<AuditDiffEntry> audits;
        try { audits = JsonSerializer.Deserialize<List<AuditDiffEntry>>(auditJson, JsonOpts) ?? []; }
        catch { audits = []; }

        return new BulkRecipientRow
        {
            Id = r.GetInt64(0),
            BatchId = r.GetInt64(1),
            EnvelopeCode = r.GetString(2),
            FullName = r.GetString(3),
            Email = r.GetString(4),
            TaxOrCccd = r.GetString(5),
            Position = r.GetString(6),
            SalaryVnd = Convert.ToDecimal(r.GetDouble(7)),
            Status = r.GetString(8),
            RemindCount = r.GetInt32(9),
            LastSentAtUtc = r.IsDBNull(10) ? "" : r.GetString(10),
            LastRemindedAtUtc = r.IsDBNull(11) ? "" : r.GetString(11),
            SignedAtUtc = r.IsDBNull(12) ? "" : r.GetString(12),
            MergedSummary = r.IsDBNull(13) ? "" : r.GetString(13),
            AuditJson = auditJson,
            AuditEntries = audits
        };
    }

    private static void AddParam(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }
}
