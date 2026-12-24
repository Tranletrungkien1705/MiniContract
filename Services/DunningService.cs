using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public sealed record LateFeeCalculationResult(
    int DaysOverdue,
    int GracePeriodDays,
    int BillableDays,
    decimal PrincipalVnd,
    decimal LateFeeVnd,
    decimal TotalDueVnd);

/// <summary>
/// Bộ tính phí chậm thanh toán minh bạch theo số ngày quá hạn, thời gian ân hạn và trần lãi phạt tối đa.
/// </summary>
public static class LateFeeCalculator
{
    public static LateFeeCalculationResult Calculate(
        decimal principalVnd,
        int daysOverdue,
        int gracePeriodDays,
        decimal dailyLateFeePct,
        decimal flatLateFeeVnd,
        decimal maxLateFeePct)
    {
        var safePrincipal = Math.Max(0m, Math.Round(principalVnd, 2, MidpointRounding.AwayFromZero));
        var safeGrace = Math.Max(0, gracePeriodDays);
        if (safePrincipal <= 0m || daysOverdue <= safeGrace)
            return new LateFeeCalculationResult(daysOverdue, safeGrace, 0, safePrincipal, 0m, safePrincipal);

        var billableDays = daysOverdue - safeGrace;
        var dailyRate = Math.Max(0m, dailyLateFeePct) / 100m;
        var rawFee = safePrincipal * dailyRate * billableDays + Math.Max(0m, flatLateFeeVnd);
        var maxCap = maxLateFeePct > 0m
            ? safePrincipal * (maxLateFeePct / 100m)
            : decimal.MaxValue;
        var lateFee = Math.Round(Math.Min(rawFee, maxCap), 2, MidpointRounding.AwayFromZero);
        var totalDue = Math.Round(safePrincipal + lateFee, 2, MidpointRounding.AwayFromZero);

        return new LateFeeCalculationResult(daysOverdue, safeGrace, billableDays, safePrincipal, lateFee, totalDue);
    }
}

public static class DunningPolicyCatalog
{
    public static readonly IReadOnlyDictionary<string, DunningPolicy> Policies =
        new Dictionary<string, DunningPolicy>(StringComparer.OrdinalIgnoreCase)
        {
            ["STANDARD"] = new DunningPolicy
            {
                Code = "STANDARD",
                Name = "Chuẩn B2B (Ân hạn 3 ngày · 0.05%/ngày)",
                GracePeriodDays = 3,
                DailyLateFeePct = 0.05m,
                FlatLateFeeVnd = 0m,
                MaxLateFeePct = 8.0m,
                EscalateOnDay = 30,
                AutoPauseOnDispute = true
            },
            ["STRICT"] = new DunningPolicy
            {
                Code = "STRICT",
                Name = "Nghiêm ngặt SaaS (Ân hạn 1 ngày · 0.08%/ngày + Phí cố định)",
                GracePeriodDays = 1,
                DailyLateFeePct = 0.08m,
                FlatLateFeeVnd = 100_000m,
                MaxLateFeePct = 10.0m,
                EscalateOnDay = 14,
                AutoPauseOnDispute = true
            },
            ["ENTERPRISE_GRACE"] = new DunningPolicy
            {
                Code = "ENTERPRISE_GRACE",
                Name = "Enterprise Khách hàng Lớn (Ân hạn 7 ngày · 0.03%/ngày)",
                GracePeriodDays = 7,
                DailyLateFeePct = 0.03m,
                FlatLateFeeVnd = 0m,
                MaxLateFeePct = 5.0m,
                EscalateOnDay = 45,
                AutoPauseOnDispute = true
            }
        };

    public static string NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return "STANDARD";
        var key = code.Trim().ToUpperInvariant();
        return Policies.ContainsKey(key) ? key : "STANDARD";
    }
}

public record UpsertDunningScheduleRequest(
    string ScheduleCode,
    string Name,
    string PolicyCode = "STANDARD",
    string CadenceDaysCsv = "3,7,14,30",
    int GracePeriodDays = 3,
    decimal DailyLateFeePct = 0.05m,
    decimal FlatLateFeeVnd = 0m,
    decimal MaxLateFeePct = 8.0m,
    string Channel = "EMAIL",
    string? SubjectTemplate = null,
    string? BodyTemplate = null,
    bool IsActive = true);

public record RunDunningPreviewRequest(
    long? ScheduleId = null,
    DateTime? AsOfUtc = null,
    bool Commit = false,
    bool IncludeAllOverdue = true,
    bool SkipAlreadySent = false);

public record PauseDunningRequest(
    bool IsPaused = true,
    string? Reason = null);

public record DunningSummaryDto(
    int TotalSchedules,
    int ActiveSchedules,
    int OverdueTargetsCount,
    int PausedTargetsCount,
    int TotalLogsCount,
    decimal TotalPrincipalOverdueVnd,
    decimal TotalAccruedLateFeeVnd);

public record DunningScheduleListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    DunningSummaryDto Summary,
    IReadOnlyList<DunningPolicy> Policies,
    List<DunningSchedule> Items);

public record OverdueTargetDto(
    string TargetType,
    long TargetId,
    string TargetCode,
    string CustomerName,
    string CustomerEmail,
    DateTime DueDateUtc,
    int DaysOverdue,
    decimal PrincipalVnd,
    decimal LateFeeVnd,
    decimal TotalDueVnd,
    bool IsPaused,
    string? PauseReason,
    DateTime? LastRemindedAtUtc);

public record DunningPreviewItemDto(
    string TargetType,
    long TargetId,
    string TargetCode,
    string CustomerName,
    string CustomerEmail,
    int DaysOverdue,
    int MatchedCadenceDay,
    decimal PrincipalVnd,
    decimal LateFeeVnd,
    decimal TotalDueVnd,
    string Channel,
    string Action,
    string Reason);

public record DunningPreviewResponse(
    DateTime EvaluatedAtUtc,
    long ScheduleId,
    string ScheduleCode,
    bool Committed,
    int CandidateCount,
    int ActionableCount,
    int PausedSkippedCount,
    int CommittedLogCount,
    decimal TotalLateFeeVnd,
    List<DunningPreviewItemDto> Items);

public record DunningLogsResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    List<DunningExecutionLog> Items);

public interface IDunningService
{
    Task<DunningScheduleListResponse> ListSchedulesAsync(string? q = null, bool? isActive = null, int page = 1, int pageSize = 15, CancellationToken ct = default);
    Task<(bool Ok, string Message, DunningSchedule? Data)> CreateScheduleAsync(UpsertDunningScheduleRequest req, CancellationToken ct = default);
    Task<(bool Ok, string Message, DunningSchedule? Data)> UpdateScheduleAsync(long id, UpsertDunningScheduleRequest req, CancellationToken ct = default);
    Task<List<OverdueTargetDto>> GetOverdueTargetsAsync(DateTime? asOfUtc = null, CancellationToken ct = default);
    Task<(bool Ok, string Message, DunningPreviewResponse? Data)> RunPreviewAsync(RunDunningPreviewRequest req, string actor, CancellationToken ct = default);
    Task<(bool Ok, string Message, DunningPauseState? Data)> PauseDunningAsync(string targetType, long targetId, PauseDunningRequest? req, string actor, CancellationToken ct = default);
    Task<DunningLogsResponse> ListLogsAsync(string? targetType = null, long? targetId = null, string? status = null, string? q = null, int page = 1, int pageSize = 20, CancellationToken ct = default);
}

public sealed class DunningService(AppDbContext db, ILogger<DunningService> logger) : IDunningService
{
    private static readonly HashSet<string> ValidChannels = new(StringComparer.OrdinalIgnoreCase)
    {
        "EMAIL", "SMS", "ZALO", "MULTI"
    };

    public static List<int> ParseCadenceDays(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return [];
        return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var d) ? d : -1)
            .Where(d => d > 0 && d <= 365)
            .Distinct()
            .OrderBy(d => d)
            .ToList();
    }

    private static string NormalizeChannel(string? channel)
    {
        if (string.IsNullOrWhiteSpace(channel)) return "EMAIL";
        var c = channel.Trim().ToUpperInvariant();
        return ValidChannels.Contains(c) ? c : "EMAIL";
    }

    public async Task<DunningScheduleListResponse> ListSchedulesAsync(
        string? q = null,
        bool? isActive = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var allSchedules = await db.DunningSchedules.AsNoTracking().ToListAsync(ct);
        var pausedCount = await db.DunningPauseStates.AsNoTracking().CountAsync(x => x.IsPaused, ct);
        var logsCount = await db.DunningExecutionLogs.AsNoTracking().CountAsync(ct);
        var overdueTargets = await GetOverdueTargetsAsync(null, ct);

        var summary = new DunningSummaryDto(
            TotalSchedules: allSchedules.Count,
            ActiveSchedules: allSchedules.Count(x => x.IsActive),
            OverdueTargetsCount: overdueTargets.Count,
            PausedTargetsCount: pausedCount,
            TotalLogsCount: logsCount,
            TotalPrincipalOverdueVnd: overdueTargets.Sum(x => x.PrincipalVnd),
            TotalAccruedLateFeeVnd: overdueTargets.Sum(x => x.LateFeeVnd));

        var query = db.DunningSchedules.AsNoTracking().AsQueryable();
        if (isActive.HasValue)
            query = query.Where(x => x.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.ScheduleCode, term) ||
                EF.Functions.Like(x.Name, term) ||
                EF.Functions.Like(x.PolicyCode, term));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var items = await query
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new DunningScheduleListResponse(
            page,
            pageSize,
            totalCount,
            totalPages,
            summary,
            DunningPolicyCatalog.Policies.Values.ToList(),
            items);
    }

    public async Task<(bool Ok, string Message, DunningSchedule? Data)> CreateScheduleAsync(
        UpsertDunningScheduleRequest req,
        CancellationToken ct = default)
    {
        if (req is null)
            return (false, "Dữ liệu lịch nhắc nợ không hợp lệ.", null);

        var code = (req.ScheduleCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            return (false, "Vui lòng nhập Mã lịch nhắc nợ (ScheduleCode).", null);
        if (string.IsNullOrWhiteSpace(req.Name))
            return (false, "Vui lòng nhập Tên lịch nhắc nợ.", null);

        var cadence = ParseCadenceDays(req.CadenceDaysCsv);
        if (cadence.Count == 0)
            return (false, "Mốc ngày nhắc nợ (CadenceDaysCsv) phải chứa ít nhất 1 số ngày nguyên dương (VD: 3,7,14,30).", null);
        if (req.GracePeriodDays < 0 || req.DailyLateFeePct < 0m || req.FlatLateFeeVnd < 0m || req.MaxLateFeePct < 0m)
            return (false, "Thông số ân hạn và phí phạt chậm trả không được âm.", null);

        var exists = await db.DunningSchedules.AnyAsync(x => x.ScheduleCode.ToLower() == code.ToLower(), ct);
        if (exists)
            return (false, $"Mã lịch nhắc nợ '{code}' đã tồn tại.", null);

        var now = DateTime.UtcNow;
        var entity = new DunningSchedule
        {
            ScheduleCode = code,
            Name = req.Name.Trim(),
            PolicyCode = DunningPolicyCatalog.NormalizeCode(req.PolicyCode),
            CadenceDaysCsv = string.Join(",", cadence),
            GracePeriodDays = req.GracePeriodDays,
            DailyLateFeePct = Math.Round(req.DailyLateFeePct, 4, MidpointRounding.AwayFromZero),
            FlatLateFeeVnd = Math.Round(req.FlatLateFeeVnd, 2, MidpointRounding.AwayFromZero),
            MaxLateFeePct = Math.Round(req.MaxLateFeePct, 2, MidpointRounding.AwayFromZero),
            Channel = NormalizeChannel(req.Channel),
            SubjectTemplate = string.IsNullOrWhiteSpace(req.SubjectTemplate)
                ? "[VinaCore] Nhắc thanh toán quá hạn {{TargetCode}}"
                : req.SubjectTemplate.Trim(),
            BodyTemplate = string.IsNullOrWhiteSpace(req.BodyTemplate)
                ? "Khoản thanh toán {{TargetCode}} của {{CustomerName}} quá hạn {{DaysOverdue}} ngày. Tổng phải thu: {{TotalDueVnd}}."
                : req.BodyTemplate.Trim(),
            IsActive = req.IsActive,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.DunningSchedules.Add(entity);
        await db.SaveChangesAsync(ct);
        return (true, $"Đã tạo lịch nhắc nợ {entity.ScheduleCode}.", entity);
    }

    public async Task<(bool Ok, string Message, DunningSchedule? Data)> UpdateScheduleAsync(
        long id,
        UpsertDunningScheduleRequest req,
        CancellationToken ct = default)
    {
        if (req is null)
            return (false, "Dữ liệu cập nhật lịch nhắc nợ không hợp lệ.", null);

        var entity = await db.DunningSchedules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            return (false, "Không tìm thấy lịch nhắc nợ.", null);

        var cadence = ParseCadenceDays(req.CadenceDaysCsv);
        if (cadence.Count == 0)
            return (false, "Mốc ngày nhắc nợ phải chứa ít nhất 1 số ngày nguyên dương.", null);
        if (req.GracePeriodDays < 0 || req.DailyLateFeePct < 0m || req.FlatLateFeeVnd < 0m || req.MaxLateFeePct < 0m)
            return (false, "Thông số ân hạn và phí phạt chậm trả không được âm.", null);

        if (!string.IsNullOrWhiteSpace(req.Name)) entity.Name = req.Name.Trim();
        entity.PolicyCode = DunningPolicyCatalog.NormalizeCode(req.PolicyCode);
        entity.CadenceDaysCsv = string.Join(",", cadence);
        entity.GracePeriodDays = req.GracePeriodDays;
        entity.DailyLateFeePct = Math.Round(req.DailyLateFeePct, 4, MidpointRounding.AwayFromZero);
        entity.FlatLateFeeVnd = Math.Round(req.FlatLateFeeVnd, 2, MidpointRounding.AwayFromZero);
        entity.MaxLateFeePct = Math.Round(req.MaxLateFeePct, 2, MidpointRounding.AwayFromZero);
        entity.Channel = NormalizeChannel(req.Channel);
        if (!string.IsNullOrWhiteSpace(req.SubjectTemplate)) entity.SubjectTemplate = req.SubjectTemplate.Trim();
        if (!string.IsNullOrWhiteSpace(req.BodyTemplate)) entity.BodyTemplate = req.BodyTemplate.Trim();
        entity.IsActive = req.IsActive;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return (true, $"Đã cập nhật lịch nhắc nợ {entity.ScheduleCode}.", entity);
    }

    public async Task<List<OverdueTargetDto>> GetOverdueTargetsAsync(
        DateTime? asOfUtc = null,
        CancellationToken ct = default)
    {
        var now = (asOfUtc ?? DateTime.UtcNow).ToUniversalTime();
        var primarySchedule = await db.DunningSchedules
            .AsNoTracking()
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);

        var grace = primarySchedule?.GracePeriodDays ?? 3;
        var dailyPct = primarySchedule?.DailyLateFeePct ?? 0.05m;
        var flatVnd = primarySchedule?.FlatLateFeeVnd ?? 0m;
        var maxPct = primarySchedule?.MaxLateFeePct ?? 8.0m;

        var pauseStates = await db.DunningPauseStates
            .AsNoTracking()
            .ToListAsync(ct);
        var pauseMap = pauseStates.ToDictionary(x => (x.TargetType.ToUpperInvariant(), x.TargetId));

        var latestLogs = await db.DunningExecutionLogs
            .AsNoTracking()
            .Where(l => l.Status == "Sent")
            .GroupBy(l => new { l.TargetType, l.TargetId })
            .Select(g => new { g.Key.TargetType, g.Key.TargetId, Last = g.Max(x => x.ExecutedAtUtc) })
            .ToListAsync(ct);
        var lastLogMap = latestLogs.ToDictionary(x => (x.TargetType.ToUpperInvariant(), x.TargetId), x => x.Last);

        var results = new List<OverdueTargetDto>();

        // 1. Overdue contracts with unpaid balance or past EffDateEnd
        var contracts = await db.Contracts
            .AsNoTracking()
            .Include(c => c.Parties)
            .Where(c => c.Status != ContractStatus.Cancelled && c.EffStatus != EffStatus.Finished)
            .ToListAsync(ct);

        foreach (var c in contracts)
        {
            var principal = c.ValRemain > 0m ? c.ValRemain : (c.ValPaymented < c.Value ? c.Value - c.ValPaymented : 0m);
            if (principal <= 0m && c.EffDateEnd != null && c.EffDateEnd.Value.Date < now.Date)
                principal = c.Value;

            if (principal <= 0m) continue;

            DateTime? dueDateUtc = c.EffDateEnd?.ToUniversalTime();
            if (dueDateUtc == null || dueDateUtc.Value.Date >= now.Date)
            {
                // Fallback: if contract has unpaid ValRemain and ContractDate > 30 days ago
                var baseDate = (c.ContractDate ?? c.CreatedAt).ToUniversalTime();
                var inferredDue = baseDate.AddDays(30);
                if (inferredDue.Date >= now.Date) continue;
                dueDateUtc = inferredDue;
            }

            var daysOverdue = Math.Max(1, (int)(now.Date - dueDateUtc.Value.Date).TotalDays);
            var calc = LateFeeCalculator.Calculate(principal, daysOverdue, grace, dailyPct, flatVnd, maxPct);
            var partner = c.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB) ?? c.Parties.FirstOrDefault();
            var key = ("CONTRACT", (long)c.Id);
            pauseMap.TryGetValue(key, out var pause);
            lastLogMap.TryGetValue(key, out var lastSent);

            results.Add(new OverdueTargetDto(
                TargetType: "CONTRACT",
                TargetId: c.Id,
                TargetCode: c.DisplayNo,
                CustomerName: partner?.CustomerName ?? partner?.Name ?? c.Title,
                CustomerEmail: partner?.Email ?? c.EMailCreate ?? "ketoan@vinacore.vn",
                DueDateUtc: dueDateUtc.Value,
                DaysOverdue: daysOverdue,
                PrincipalVnd: calc.PrincipalVnd,
                LateFeeVnd: calc.LateFeeVnd,
                TotalDueVnd: calc.TotalDueVnd,
                IsPaused: pause?.IsPaused ?? false,
                PauseReason: pause?.Reason,
                LastRemindedAtUtc: lastSent == default ? null : lastSent));
        }

        // 2. Overdue subscription invoices (net-7 payment term from IssuedAtUtc)
        var invoices = await db.SubscriptionInvoiceRuns
            .AsNoTracking()
            .Where(r => r.Status == "Issued")
            .ToListAsync(ct);

        var subMap = await db.ContractSubscriptionSchedules
            .AsNoTracking()
            .ToDictionaryAsync(s => s.Id, ct);

        foreach (var inv in invoices)
        {
            var dueDateUtc = inv.IssuedAtUtc.ToUniversalTime().AddDays(7);
            if (dueDateUtc.Date >= now.Date) continue;

            var daysOverdue = Math.Max(1, (int)(now.Date - dueDateUtc.Date).TotalDays);
            var calc = LateFeeCalculator.Calculate(inv.TotalAmountVnd, daysOverdue, grace, dailyPct, flatVnd, maxPct);
            subMap.TryGetValue(inv.SubscriptionId, out var sub);
            var key = ("INVOICE", inv.Id);
            pauseMap.TryGetValue(key, out var pause);
            lastLogMap.TryGetValue(key, out var lastSent);

            results.Add(new OverdueTargetDto(
                TargetType: "INVOICE",
                TargetId: inv.Id,
                TargetCode: inv.InvoiceNo,
                CustomerName: sub?.CustomerName ?? inv.SubscriptionCode,
                CustomerEmail: "billing@vinacore.vn",
                DueDateUtc: dueDateUtc,
                DaysOverdue: daysOverdue,
                PrincipalVnd: calc.PrincipalVnd,
                LateFeeVnd: calc.LateFeeVnd,
                TotalDueVnd: calc.TotalDueVnd,
                IsPaused: pause?.IsPaused ?? false,
                PauseReason: pause?.Reason,
                LastRemindedAtUtc: lastSent == default ? null : lastSent));
        }

        return results.OrderByDescending(x => x.DaysOverdue).ThenByDescending(x => x.TotalDueVnd).ToList();
    }

    public async Task<(bool Ok, string Message, DunningPreviewResponse? Data)> RunPreviewAsync(
        RunDunningPreviewRequest req,
        string actor,
        CancellationToken ct = default)
    {
        req ??= new RunDunningPreviewRequest();
        var now = (req.AsOfUtc ?? DateTime.UtcNow).ToUniversalTime();

        var schedule = req.ScheduleId.HasValue && req.ScheduleId.Value > 0
            ? await db.DunningSchedules.AsNoTracking().FirstOrDefaultAsync(x => x.Id == req.ScheduleId.Value, ct)
            : await db.DunningSchedules.AsNoTracking().OrderByDescending(x => x.IsActive).ThenBy(x => x.Id).FirstOrDefaultAsync(ct);

        if (schedule is null)
            return (false, "Chưa có lịch nhắc nợ nào được cấu hình.", null);

        var cadenceDays = ParseCadenceDays(schedule.CadenceDaysCsv);
        if (cadenceDays.Count == 0) cadenceDays = [3, 7, 14, 30];

        var targets = await GetOverdueTargetsAsync(now, ct);
        var items = new List<DunningPreviewItemDto>();
        var logsToInsert = new List<DunningExecutionLog>();
        int pausedSkipped = 0;
        int actionableCount = 0;

        // Lượt chạy tự động lặp lại 15 phút một lần: mỗi khoản nợ chỉ nhắc một lần cho mỗi mốc ngày.
        var oldest = now.AddDays(-1 - targets.Select(t => t.DaysOverdue).DefaultIfEmpty().Max());
        var sent = req.SkipAlreadySent
            ? await db.DunningExecutionLogs.AsNoTracking().Where(l => l.Status == "Sent" && l.ExecutedAtUtc >= oldest).Select(l => new { l.TargetType, l.TargetId, l.CadenceDay, l.ExecutedAtUtc }).ToListAsync(ct)
            : [];

        foreach (var t in targets)
        {
            var matchedCadence = cadenceDays.LastOrDefault(d => t.DaysOverdue >= d);
            if (matchedCadence <= 0 && !req.IncludeAllOverdue)
                continue;

            if (sent.Any(l => l.TargetType == t.TargetType && l.TargetId == t.TargetId && l.CadenceDay == matchedCadence && l.ExecutedAtUtc >= now.AddDays(-1 - t.DaysOverdue)))
                continue;

            var calc = LateFeeCalculator.Calculate(
                t.PrincipalVnd,
                t.DaysOverdue,
                schedule.GracePeriodDays,
                schedule.DailyLateFeePct,
                schedule.FlatLateFeeVnd,
                schedule.MaxLateFeePct);

            if (t.IsPaused)
            {
                pausedSkipped++;
                items.Add(new DunningPreviewItemDto(
                    t.TargetType, t.TargetId, t.TargetCode, t.CustomerName, t.CustomerEmail,
                    t.DaysOverdue, matchedCadence, calc.PrincipalVnd, calc.LateFeeVnd, calc.TotalDueVnd,
                    schedule.Channel, "SkippedPaused",
                    string.IsNullOrWhiteSpace(t.PauseReason) ? "Đang tạm dừng nhắc nợ" : $"Tạm dừng: {t.PauseReason}"));
                continue;
            }

            if (t.DaysOverdue <= schedule.GracePeriodDays && matchedCadence <= 0)
            {
                items.Add(new DunningPreviewItemDto(
                    t.TargetType, t.TargetId, t.TargetCode, t.CustomerName, t.CustomerEmail,
                    t.DaysOverdue, 0, calc.PrincipalVnd, 0m, calc.PrincipalVnd,
                    schedule.Channel, "InGracePeriod",
                    $"Trong thời gian ân hạn ({schedule.GracePeriodDays} ngày)."));
                continue;
            }

            actionableCount++;
            var cadenceLabel = matchedCadence > 0 ? matchedCadence : t.DaysOverdue;
            var msg = $"Nhắc nợ mốc +{cadenceLabel} ngày qua {schedule.Channel} (Phí phạt: {calc.LateFeeVnd:N0} đ).";
            items.Add(new DunningPreviewItemDto(
                t.TargetType, t.TargetId, t.TargetCode, t.CustomerName, t.CustomerEmail,
                t.DaysOverdue, cadenceLabel, calc.PrincipalVnd, calc.LateFeeVnd, calc.TotalDueVnd,
                schedule.Channel, req.Commit ? "Dispatched" : "ReadyToSend", msg));

            if (req.Commit)
            {
                logsToInsert.Add(new DunningExecutionLog
                {
                    ScheduleId = schedule.Id,
                    ScheduleCode = schedule.ScheduleCode,
                    TargetType = t.TargetType,
                    TargetId = t.TargetId,
                    TargetCode = t.TargetCode,
                    CustomerName = t.CustomerName,
                    CustomerEmail = t.CustomerEmail,
                    DaysOverdue = t.DaysOverdue,
                    CadenceDay = cadenceLabel,
                    PrincipalVnd = calc.PrincipalVnd,
                    LateFeeVnd = calc.LateFeeVnd,
                    TotalDueVnd = calc.TotalDueVnd,
                    Channel = schedule.Channel,
                    Status = "Sent",
                    Message = $"{msg} (Thực thi bởi {actor})",
                    ExecutedAtUtc = now
                });
            }
        }

        if (logsToInsert.Count > 0)
        {
            db.DunningExecutionLogs.AddRange(logsToInsert);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Dunning commit dispatched {Count} overdue reminders under schedule {Code}.", logsToInsert.Count, schedule.ScheduleCode);
        }

        var response = new DunningPreviewResponse(
            EvaluatedAtUtc: now,
            ScheduleId: schedule.Id,
            ScheduleCode: schedule.ScheduleCode,
            Committed: req.Commit,
            CandidateCount: items.Count,
            ActionableCount: actionableCount,
            PausedSkippedCount: pausedSkipped,
            CommittedLogCount: logsToInsert.Count,
            TotalLateFeeVnd: items.Where(x => x.Action != "SkippedPaused").Sum(x => x.LateFeeVnd),
            Items: items);

        var summaryMsg = req.Commit
            ? $"Đã gửi {logsToInsert.Count} thông báo nhắc nợ (bỏ qua {pausedSkipped} mục đang tạm dừng)."
            : $"Xem trước {actionableCount} mục đủ điều kiện nhắc nợ (bỏ qua {pausedSkipped} mục đang tạm dừng).";

        return (true, summaryMsg, response);
    }

    public async Task<(bool Ok, string Message, DunningPauseState? Data)> PauseDunningAsync(
        string targetType,
        long targetId,
        PauseDunningRequest? req,
        string actor,
        CancellationToken ct = default)
    {
        var normType = (targetType ?? "").Trim().ToUpperInvariant();
        if (normType is not ("CONTRACT" or "INVOICE"))
            return (false, "Loại đối tượng nhắc nợ phải là CONTRACT hoặc INVOICE.", null);

        string targetCode;
        string customerName = "";
        decimal principal = 0m;

        if (normType == "CONTRACT")
        {
            var contract = await db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == (int)targetId, ct);
            if (contract is null)
                return (false, $"Không tìm thấy hợp đồng #{targetId}.", null);
            targetCode = contract.DisplayNo;
            customerName = contract.Title;
            principal = contract.ValRemain > 0m ? contract.ValRemain : contract.Value;
        }
        else
        {
            var invoice = await db.SubscriptionInvoiceRuns.AsNoTracking().FirstOrDefaultAsync(i => i.Id == targetId, ct);
            if (invoice is null)
                return (false, $"Không tìm thấy hóa đơn #{targetId}.", null);
            targetCode = invoice.InvoiceNo;
            customerName = invoice.SubscriptionCode;
            principal = invoice.TotalAmountVnd;
        }

        var isPaused = req?.IsPaused ?? true;
        var reason = string.IsNullOrWhiteSpace(req?.Reason)
            ? (isPaused ? "Tạm dừng nhắc nợ theo yêu cầu kế toán/CSKH" : "Mở lại luồng nhắc nợ tự động")
            : req!.Reason!.Trim();
        var now = DateTime.UtcNow;

        var existing = await db.DunningPauseStates
            .FirstOrDefaultAsync(x => x.TargetType == normType && x.TargetId == targetId, ct);

        if (existing is null)
        {
            existing = new DunningPauseState
            {
                TargetType = normType,
                TargetId = targetId,
                TargetCode = targetCode,
                IsPaused = isPaused,
                Reason = reason,
                PausedBy = actor,
                UpdatedAtUtc = now
            };
            db.DunningPauseStates.Add(existing);
        }
        else
        {
            existing.TargetCode = targetCode;
            existing.IsPaused = isPaused;
            existing.Reason = reason;
            existing.PausedBy = actor;
            existing.UpdatedAtUtc = now;
        }

        db.DunningExecutionLogs.Add(new DunningExecutionLog
        {
            ScheduleId = 0,
            ScheduleCode = "MANUAL-PAUSE",
            TargetType = normType,
            TargetId = targetId,
            TargetCode = targetCode,
            CustomerName = customerName,
            CustomerEmail = "",
            DaysOverdue = 0,
            CadenceDay = 0,
            PrincipalVnd = principal,
            LateFeeVnd = 0m,
            TotalDueVnd = principal,
            Channel = "SYSTEM",
            Status = isPaused ? "Paused" : "Resumed",
            Message = $"{(isPaused ? "Tạm dừng" : "Kích hoạt lại")} nhắc nợ bởi {actor}: {reason}",
            ExecutedAtUtc = now
        });

        await db.SaveChangesAsync(ct);
        return (true, isPaused ? $"Đã tạm dừng nhắc nợ cho {targetCode}." : $"Đã mở lại nhắc nợ cho {targetCode}.", existing);
    }

    public async Task<DunningLogsResponse> ListLogsAsync(
        string? targetType = null,
        long? targetId = null,
        string? status = null,
        string? q = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.DunningExecutionLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(targetType))
        {
            var nt = targetType.Trim().ToUpperInvariant();
            query = query.Where(x => x.TargetType == nt);
        }
        if (targetId.HasValue && targetId.Value > 0)
            query = query.Where(x => x.TargetId == targetId.Value);
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            query = query.Where(x => x.Status.ToLower() == st.ToLower());
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.TargetCode, term) ||
                EF.Functions.Like(x.CustomerName, term) ||
                EF.Functions.Like(x.ScheduleCode, term) ||
                EF.Functions.Like(x.Message, term));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.ExecutedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new DunningLogsResponse(page, pageSize, totalCount, totalPages, items);
    }
}
