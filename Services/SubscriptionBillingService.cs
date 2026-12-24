using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public record CreateSubscriptionRequest(
    string SubscriptionCode,
    string ContractCode,
    string? CustomerCode,
    string CustomerName,
    string PlanName,
    string BillingCycle,
    decimal AmountVnd,
    decimal VatRatePct = 10m,
    DateTime? NextRunDateUtc = null,
    bool AutoIssueTt78 = true);

public record UpdateSubscriptionRequest(
    string? ContractCode = null,
    string? CustomerCode = null,
    string? CustomerName = null,
    string? PlanName = null,
    string? BillingCycle = null,
    decimal? AmountVnd = null,
    decimal? VatRatePct = null,
    DateTime? NextRunDateUtc = null,
    bool? AutoIssueTt78 = null);

public record UpdateSubscriptionStatusRequest(string Status);

public record SubscriptionSummaryDto(
    int TotalSchedules,
    int ActiveCount,
    int PausedCount,
    int CancelledCount,
    int DueCount,
    decimal MrrVnd,
    int TotalIssuedRuns);

public record SubscriptionListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    SubscriptionSummaryDto Summary,
    List<ContractSubscriptionSchedule> Items);

public record SubscriptionRunDueResult(
    DateTime ProcessedAtUtc,
    int DueFoundCount,
    int IssuedCount,
    int SkippedDuplicateCount,
    List<SubscriptionInvoiceRun> Runs);

public record SubscriptionRunsResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    List<SubscriptionInvoiceRun> Items);

public interface ISubscriptionBillingService
{
    Task<SubscriptionListResponse> ListAsync(
        string? status = null,
        string? cycle = null,
        string? q = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default);

    Task<(bool Ok, string Message, ContractSubscriptionSchedule? Data)> CreateAsync(
        CreateSubscriptionRequest req,
        CancellationToken ct = default);

    Task<(bool Ok, string Message, ContractSubscriptionSchedule? Data)> UpdateAsync(
        long id,
        UpdateSubscriptionRequest req,
        CancellationToken ct = default);

    Task<(bool Ok, string Message, ContractSubscriptionSchedule? Data)> UpdateStatusAsync(
        long id,
        string status,
        CancellationToken ct = default);

    Task<SubscriptionRunDueResult> RunDueCyclesAsync(
        DateTime? asOfUtc = null,
        CancellationToken ct = default);

    Task<(bool Ok, string Message, SubscriptionInvoiceRun? Data)> GenerateRecurringRunAsync(
        long id,
        DateTime? asOfUtc = null,
        CancellationToken ct = default);

    Task<SubscriptionRunsResponse> ListRunsAsync(
        long? subscriptionId = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default);
}

public sealed class SubscriptionBillingService(AppDbContext db) : ISubscriptionBillingService
{
    private static readonly HashSet<string> ValidCycles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Monthly", "Quarterly", "Yearly"
    };

    private static readonly HashSet<string> ValidStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Active", "Paused", "Cancelled"
    };

    public static string? NormalizeCycle(string? cycle)
    {
        if (string.IsNullOrWhiteSpace(cycle)) return null;
        var trimmed = cycle.Trim();
        return ValidCycles.FirstOrDefault(x => string.Equals(x, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static string? NormalizeStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        var trimmed = status.Trim();
        return ValidStatuses.FirstOrDefault(x => string.Equals(x, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static string ComputePeriodKey(DateTime dtUtc, string billingCycle)
        => billingCycle switch
        {
            "Quarterly" => $"{dtUtc.Year}-Q{(dtUtc.Month - 1) / 3 + 1}",
            "Yearly" => dtUtc.ToString("yyyy"),
            _ => dtUtc.ToString("yyyy-MM")
        };

    public static DateTime AdvanceNextRunDate(DateTime dtUtc, string billingCycle)
        => billingCycle switch
        {
            "Quarterly" => dtUtc.AddMonths(3),
            "Yearly" => dtUtc.AddYears(1),
            _ => dtUtc.AddMonths(1)
        };

    public async Task<SubscriptionListResponse> ListAsync(
        string? status = null,
        string? cycle = null,
        string? q = null,
        int page = 1,
        int pageSize = 15,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var now = DateTime.UtcNow;
        var allForSummary = await db.ContractSubscriptionSchedules
            .AsNoTracking()
            .Select(x => new { x.Status, x.BillingCycle, x.AmountVnd, x.NextRunDateUtc })
            .ToListAsync(ct);

        var totalRuns = await db.SubscriptionInvoiceRuns.AsNoTracking().CountAsync(ct);
        var activeRows = allForSummary.Where(x => x.Status == "Active").ToList();
        var mrr = activeRows.Sum(x => x.BillingCycle switch
        {
            "Quarterly" => Math.Round(x.AmountVnd / 3m, 2, MidpointRounding.AwayFromZero),
            "Yearly" => Math.Round(x.AmountVnd / 12m, 2, MidpointRounding.AwayFromZero),
            _ => x.AmountVnd
        });

        var summary = new SubscriptionSummaryDto(
            TotalSchedules: allForSummary.Count,
            ActiveCount: activeRows.Count,
            PausedCount: allForSummary.Count(x => x.Status == "Paused"),
            CancelledCount: allForSummary.Count(x => x.Status == "Cancelled"),
            DueCount: activeRows.Count(x => x.NextRunDateUtc <= now),
            MrrVnd: mrr,
            TotalIssuedRuns: totalRuns);

        var query = db.ContractSubscriptionSchedules.AsNoTracking().AsQueryable();

        var normStatus = NormalizeStatus(status);
        if (normStatus is not null)
            query = query.Where(x => x.Status == normStatus);

        var normCycle = NormalizeCycle(cycle);
        if (normCycle is not null)
            query = query.Where(x => x.BillingCycle == normCycle);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.SubscriptionCode, term) ||
                EF.Functions.Like(x.ContractCode, term) ||
                EF.Functions.Like(x.CustomerCode, term) ||
                EF.Functions.Like(x.CustomerName, term) ||
                EF.Functions.Like(x.PlanName, term));
        }

        var totalCount = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.Status == "Active")
            .ThenBy(x => x.NextRunDateUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new SubscriptionListResponse(page, pageSize, totalCount, totalPages, summary, items);
    }

    public async Task<(bool Ok, string Message, ContractSubscriptionSchedule? Data)> CreateAsync(
        CreateSubscriptionRequest req,
        CancellationToken ct = default)
    {
        if (req is null)
            return (false, "Dữ liệu lịch thu cước không hợp lệ.", null);

        var subCode = (req.SubscriptionCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(subCode))
            return (false, "Vui lòng nhập Mã lịch định kỳ (SubscriptionCode).", null);

        var contractCode = (req.ContractCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(contractCode))
            return (false, "Vui lòng nhập Số hợp đồng liên kết (ContractCode).", null);

        var customerName = (req.CustomerName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(customerName))
            return (false, "Vui lòng nhập Tên khách hàng (CustomerName).", null);

        var planName = (req.PlanName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(planName))
            return (false, "Vui lòng nhập Tên gói dịch vụ (PlanName).", null);

        var cycle = NormalizeCycle(req.BillingCycle);
        if (cycle is null)
            return (false, "Chu kỳ cước phải là Monthly, Quarterly hoặc Yearly.", null);

        if (req.AmountVnd <= 0m)
            return (false, "Giá trị thu cước (AmountVnd) phải lớn hơn 0.", null);

        if (req.VatRatePct < 0m || req.VatRatePct > 100m)
            return (false, "Thuế suất VAT phải nằm trong khoảng 0% - 100%.", null);

        var exists = await db.ContractSubscriptionSchedules
            .AnyAsync(x => x.SubscriptionCode.ToLower() == subCode.ToLower(), ct);
        if (exists)
            return (false, $"Mã lịch định kỳ '{subCode}' đã tồn tại.", null);

        var now = DateTime.UtcNow;
        var entity = new ContractSubscriptionSchedule
        {
            SubscriptionCode = subCode,
            ContractCode = contractCode,
            CustomerCode = string.IsNullOrWhiteSpace(req.CustomerCode) ? contractCode : req.CustomerCode.Trim(),
            CustomerName = customerName,
            PlanName = planName,
            BillingCycle = cycle,
            AmountVnd = Math.Round(req.AmountVnd, 2, MidpointRounding.AwayFromZero),
            VatRatePct = Math.Round(req.VatRatePct, 2, MidpointRounding.AwayFromZero),
            NextRunDateUtc = req.NextRunDateUtc?.ToUniversalTime() ?? now,
            LastInvoicedPeriod = null,
            IssuedCount = 0,
            Status = "Active",
            AutoIssueTt78 = req.AutoIssueTt78,
            CreatedAtUtc = now
        };

        db.ContractSubscriptionSchedules.Add(entity);
        await db.SaveChangesAsync(ct);

        return (true, $"Đã tạo lịch thu cước định kỳ {entity.SubscriptionCode}.", entity);
    }

    public async Task<(bool Ok, string Message, ContractSubscriptionSchedule? Data)> UpdateAsync(
        long id,
        UpdateSubscriptionRequest req,
        CancellationToken ct = default)
    {
        if (req is null)
            return (false, "Dữ liệu cập nhật lịch thu cước không hợp lệ.", null);

        var entity = await db.ContractSubscriptionSchedules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            return (false, "Không tìm thấy lịch thu cước định kỳ.", null);

        if (!string.IsNullOrWhiteSpace(req.ContractCode)) entity.ContractCode = req.ContractCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.CustomerCode)) entity.CustomerCode = req.CustomerCode.Trim();
        if (!string.IsNullOrWhiteSpace(req.CustomerName)) entity.CustomerName = req.CustomerName.Trim();
        if (!string.IsNullOrWhiteSpace(req.PlanName)) entity.PlanName = req.PlanName.Trim();
        if (!string.IsNullOrWhiteSpace(req.BillingCycle))
        {
            var cycle = NormalizeCycle(req.BillingCycle);
            if (cycle is null)
                return (false, "Chu kỳ cước phải là Monthly, Quarterly hoặc Yearly.", null);
            entity.BillingCycle = cycle;
        }
        if (req.AmountVnd.HasValue)
        {
            if (req.AmountVnd.Value <= 0m)
                return (false, "Giá trị thu cước (AmountVnd) phải lớn hơn 0.", null);
            entity.AmountVnd = Math.Round(req.AmountVnd.Value, 2, MidpointRounding.AwayFromZero);
        }
        if (req.VatRatePct.HasValue)
        {
            if (req.VatRatePct.Value < 0m || req.VatRatePct.Value > 100m)
                return (false, "Thuế suất VAT phải nằm trong khoảng 0% - 100%.", null);
            entity.VatRatePct = Math.Round(req.VatRatePct.Value, 2, MidpointRounding.AwayFromZero);
        }
        if (req.NextRunDateUtc.HasValue)
            entity.NextRunDateUtc = req.NextRunDateUtc.Value.ToUniversalTime();
        if (req.AutoIssueTt78.HasValue)
            entity.AutoIssueTt78 = req.AutoIssueTt78.Value;

        await db.SaveChangesAsync(ct);
        return (true, $"Đã cập nhật lịch thu cước định kỳ {entity.SubscriptionCode}.", entity);
    }

    public async Task<(bool Ok, string Message, ContractSubscriptionSchedule? Data)> UpdateStatusAsync(
        long id,
        string status,
        CancellationToken ct = default)
    {
        var normStatus = NormalizeStatus(status);
        if (normStatus is null)
            return (false, "Trạng thái không hợp lệ. Chỉ chấp nhận: Active, Paused, Cancelled.", null);

        var entity = await db.ContractSubscriptionSchedules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            return (false, "Không tìm thấy lịch thu cước định kỳ.", null);

        entity.Status = normStatus;
        await db.SaveChangesAsync(ct);

        return (true, $"Đã chuyển trạng thái lịch {entity.SubscriptionCode} sang {normStatus}.", entity);
    }

    public async Task<SubscriptionRunDueResult> RunDueCyclesAsync(
        DateTime? asOfUtc = null,
        CancellationToken ct = default)
    {
        var now = (asOfUtc ?? DateTime.UtcNow).ToUniversalTime();
        var dueSchedules = await db.ContractSubscriptionSchedules
            .Where(x => x.Status == "Active" && x.NextRunDateUtc <= now)
            .OrderBy(x => x.NextRunDateUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

        if (dueSchedules.Count == 0)
            return new SubscriptionRunDueResult(now, 0, 0, 0, []);

        var dueIds = dueSchedules.Select(x => x.Id).ToList();
        var existingRuns = await db.SubscriptionInvoiceRuns
            .AsNoTracking()
            .Where(r => dueIds.Contains(r.SubscriptionId))
            .Select(r => new { r.SubscriptionId, r.PeriodKey })
            .ToListAsync(ct);

        var existingSet = new HashSet<(long SubscriptionId, string PeriodKey)>(
            existingRuns.Select(r => (r.SubscriptionId, r.PeriodKey)));

        var createdRuns = new List<SubscriptionInvoiceRun>();
        int skippedDuplicateCount = 0;

        foreach (var s in dueSchedules)
        {
            var periodKey = ComputePeriodKey(s.NextRunDateUtc, s.BillingCycle);
            if (!existingSet.Add((s.Id, periodKey)))
            {
                skippedDuplicateCount++;
                continue;
            }

            var net = Math.Round(s.AmountVnd, 2, MidpointRounding.AwayFromZero);
            var vat = Math.Round(net * s.VatRatePct / 100m, 2, MidpointRounding.AwayFromZero);
            var total = net + vat;
            var nextSeq = s.IssuedCount + 1;
            var invoiceNo = s.AutoIssueTt78
                ? $"1C{now:yy}TVC-{s.Id:D4}{nextSeq:D2}"
                : $"NB{now:yy}CTR-{s.Id:D4}{nextSeq:D2}";

            var run = new SubscriptionInvoiceRun
            {
                SubscriptionId = s.Id,
                SubscriptionCode = s.SubscriptionCode,
                PeriodKey = periodKey,
                InvoiceNo = invoiceNo,
                NetAmountVnd = net,
                VatAmountVnd = vat,
                TotalAmountVnd = total,
                Status = "Issued",
                IssuedAtUtc = now
            };

            db.SubscriptionInvoiceRuns.Add(run);
            createdRuns.Add(run);

            s.LastInvoicedPeriod = periodKey;
            s.IssuedCount = nextSeq;
            s.NextRunDateUtc = AdvanceNextRunDate(s.NextRunDateUtc, s.BillingCycle);
        }

        if (createdRuns.Count > 0)
            await db.SaveChangesAsync(ct);

        return new SubscriptionRunDueResult(
            ProcessedAtUtc: now,
            DueFoundCount: dueSchedules.Count,
            IssuedCount: createdRuns.Count,
            SkippedDuplicateCount: skippedDuplicateCount,
            Runs: createdRuns);
    }

    public async Task<(bool Ok, string Message, SubscriptionInvoiceRun? Data)> GenerateRecurringRunAsync(
        long id,
        DateTime? asOfUtc = null,
        CancellationToken ct = default)
    {
        var s = await db.ContractSubscriptionSchedules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null)
            return (false, "Không tìm thấy lịch thu cước định kỳ.", null);

        if (!string.Equals(s.Status, "Active", StringComparison.OrdinalIgnoreCase))
            return (false, $"Lịch {s.SubscriptionCode} đang ở trạng thái '{s.Status}', cần kích hoạt (Active) trước khi phát hành kỳ cước.", null);

        var now = (asOfUtc ?? DateTime.UtcNow).ToUniversalTime();
        // Bấm hai lần không được phát hành luôn hóa đơn của kỳ sau; sớm nhất là 31 ngày trước ngày bắt đầu kỳ.
        if (s.NextRunDateUtc.Date > now.Date.AddDays(31))
            return (false, $"Lịch {s.SubscriptionCode} chưa tới kỳ thu tiếp theo ({s.NextRunDateUtc:dd/MM/yyyy}).", null);

        var periodKey = ComputePeriodKey(s.NextRunDateUtc, s.BillingCycle);
        var dup = await db.SubscriptionInvoiceRuns
            .AsNoTracking()
            .AnyAsync(r => r.SubscriptionId == s.Id && r.PeriodKey == periodKey, ct);
        if (dup)
            return (false, $"Kỳ cước {periodKey} của lịch {s.SubscriptionCode} đã được phát hành hóa đơn trước đó (bỏ qua trùng kỳ).", null);

        var net = Math.Round(s.AmountVnd, 2, MidpointRounding.AwayFromZero);
        var vat = Math.Round(net * s.VatRatePct / 100m, 2, MidpointRounding.AwayFromZero);
        var total = net + vat;
        var nextSeq = s.IssuedCount + 1;
        var invoiceNo = s.AutoIssueTt78
            ? $"1C{now:yy}TVC-{s.Id:D4}{nextSeq:D2}"
            : $"NB{now:yy}CTR-{s.Id:D4}{nextSeq:D2}";

        var run = new SubscriptionInvoiceRun
        {
            SubscriptionId = s.Id,
            SubscriptionCode = s.SubscriptionCode,
            PeriodKey = periodKey,
            InvoiceNo = invoiceNo,
            NetAmountVnd = net,
            VatAmountVnd = vat,
            TotalAmountVnd = total,
            Status = "Issued",
            IssuedAtUtc = now
        };

        db.SubscriptionInvoiceRuns.Add(run);
        s.LastInvoicedPeriod = periodKey;
        s.IssuedCount = nextSeq;
        s.NextRunDateUtc = AdvanceNextRunDate(s.NextRunDateUtc, s.BillingCycle);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) // chỉ mục duy nhất theo kỳ chặn khi nơi khác vừa phát hành đúng kỳ này
        {
            db.ChangeTracker.Clear();
            if (await db.SubscriptionInvoiceRuns.AnyAsync(r => r.SubscriptionId == id && r.PeriodKey == periodKey, ct))
                return (false, "Lịch này vừa được phát hành, hãy tải lại.", null);
            throw;
        }

        return (true, $"Đã phát hành Hóa đơn ĐT {run.InvoiceNo} cho kỳ {periodKey} ({s.SubscriptionCode}).", run);
    }

    public async Task<SubscriptionRunsResponse> ListRunsAsync(
        long? subscriptionId = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.SubscriptionInvoiceRuns.AsNoTracking().AsQueryable();
        if (subscriptionId.HasValue && subscriptionId.Value > 0)
            query = query.Where(x => x.SubscriptionId == subscriptionId.Value);

        var totalCount = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var items = await query
            .OrderByDescending(x => x.IssuedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new SubscriptionRunsResponse(page, pageSize, totalCount, totalPages, items);
    }
}
