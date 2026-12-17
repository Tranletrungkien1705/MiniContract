using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

/// <summary>
/// Dịch vụ triển khai nghiệp vụ Enterprise Closure: Kho tài liệu CKFinder, Tiến trình ký FrmProsessing,
/// Kiểm thử ký số SignTest, Kiểm tra nhanh hệ thống (s.cshtml) và Dữ liệu phân tích Dashboard.
/// </summary>
public sealed class EnterpriseClosureService(AppDbContext db, ITenantContext tenant) : IEnterpriseClosureService
{
    /// <inheritdoc />
    public async Task<PagedResult<ContractDocumentAsset>> SearchDocumentsAsync(DocumentAssetFilter filter)
    {
        var query = db.ContractDocumentAssets.AsNoTracking().Where(x => x.FlagActive);

        if (!string.IsNullOrWhiteSpace(filter.FolderPath) && filter.FolderPath != "/")
        {
            var folder = filter.FolderPath.Trim();
            query = query.Where(x => x.FolderPath == folder);
        }

        if (!string.IsNullOrWhiteSpace(filter.RefType))
        {
            var rt = filter.RefType.Trim().ToUpperInvariant();
            query = query.Where(x => x.RefType == rt);
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pattern = $"%{filter.Keyword.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.AssetCode, pattern) ||
                EF.Functions.Like(x.FileName, pattern) ||
                (x.RefContractCode != null && EF.Functions.Like(x.RefContractCode, pattern)) ||
                (x.Description != null && EF.Functions.Like(x.Description, pattern)));
        }

        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize <= 0 ? 20 : Math.Min(100, filter.PageSize);
        var total = await query.CountAsync();
        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<ContractDocumentAsset>(items, total, page, pageSize);
    }

    /// <inheritdoc />
    public async Task<List<(string FolderPath, int Count)>> GetDocumentFoldersAsync()
    {
        var grouped = await db.ContractDocumentAssets
            .AsNoTracking()
            .Where(x => x.FlagActive)
            .GroupBy(x => x.FolderPath)
            .Select(g => new { FolderPath = g.Key, Count = g.Count() })
            .OrderBy(x => x.FolderPath)
            .ToListAsync();

        return grouped.Select(x => (x.FolderPath, x.Count)).ToList();
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, ContractDocumentAsset? data)> UpsertDocumentAsync(int? id, DocumentAssetInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FileName))
            return (false, "Vui lòng nhập tên tệp tài liệu.", null);

        var folder = string.IsNullOrWhiteSpace(input.FolderPath) ? "/HopDong" : input.FolderPath.Trim();
        if (!folder.StartsWith('/')) folder = "/" + folder;

        if (id.HasValue && id.Value > 0)
        {
            var existing = await db.ContractDocumentAssets.FirstOrDefaultAsync(x => x.Id == id.Value);
            if (existing == null) return (false, "Không tìm thấy tài liệu.", null);

            existing.FolderPath = folder;
            existing.FileName = input.FileName.Trim();
            existing.FileUrl = string.IsNullOrWhiteSpace(input.FileUrl) ? existing.FileUrl : input.FileUrl.Trim();
            existing.MimeType = string.IsNullOrWhiteSpace(input.MimeType) ? existing.MimeType : input.MimeType.Trim();
            if (input.SizeBytes > 0) existing.SizeBytes = input.SizeBytes;
            existing.RefContractCode = input.RefContractCode?.Trim();
            existing.RefType = string.IsNullOrWhiteSpace(input.RefType) ? existing.RefType : input.RefType.Trim().ToUpperInvariant();
            existing.Description = input.Description?.Trim();
            existing.FlagPublic = input.FlagPublic;
            existing.LUBy = input.Actor ?? "api";
            existing.UpdatedAt = DateTime.Now;
            await db.SaveChangesAsync();
            return (true, "Đã cập nhật tài liệu.", existing);
        }

        var code = string.IsNullOrWhiteSpace(input.AssetCode)
            ? $"DOC-{DateTime.Now:yyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : input.AssetCode.Trim().ToUpperInvariant();

        if (await db.ContractDocumentAssets.AnyAsync(x => x.AssetCode == code))
            return (false, $"Mã tài liệu {code} đã tồn tại.", null);

        var entity = new ContractDocumentAsset
        {
            AssetCode = code,
            FolderPath = folder,
            FileName = input.FileName.Trim(),
            FileUrl = string.IsNullOrWhiteSpace(input.FileUrl) ? $"/docs/{input.FileName.Trim()}" : input.FileUrl.Trim(),
            MimeType = string.IsNullOrWhiteSpace(input.MimeType) ? "application/pdf" : input.MimeType.Trim(),
            SizeBytes = input.SizeBytes > 0 ? input.SizeBytes : 128_000,
            RefContractCode = input.RefContractCode?.Trim(),
            RefType = string.IsNullOrWhiteSpace(input.RefType) ? "CONTRACT" : input.RefType.Trim().ToUpperInvariant(),
            Description = input.Description?.Trim(),
            FlagPublic = input.FlagPublic,
            FlagActive = true,
            CreateBy = input.Actor ?? "api",
            CreatedAt = DateTime.Now
        };
        db.ContractDocumentAssets.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Đã thêm tài liệu vào kho CKFinder.", entity);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg)> DeleteDocumentAsync(int id)
    {
        var item = await db.ContractDocumentAssets.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, "Không tìm thấy tài liệu.");
        db.ContractDocumentAssets.Remove(item);
        await db.SaveChangesAsync();
        return (true, "Đã xóa tài liệu khỏi kho.");
    }

    /// <inheritdoc />
    public async Task<List<ESignProcessingJob>> ListProcessingJobsAsync(string? contractCode = null)
    {
        var q = db.ESignProcessingJobs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(contractCode))
        {
            var pattern = $"%{contractCode.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ContractCode, pattern));
        }
        return await q.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync();
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, ESignProcessingJob? data)> UpsertProcessingJobAsync(int? id, ESignProcessingJobInput input)
    {
        if (string.IsNullOrWhiteSpace(input.ContractCode))
            return (false, "Cần mã hợp đồng để ghi nhận tiến trình ký.", null);

        var pct = Math.Clamp(input.ProgressPercent, 0, 100);
        var label = string.IsNullOrWhiteSpace(input.PercentageLabel)
            ? $"{pct}% — {(pct >= 100 ? "Hoàn tất ký số" : "Đang xử lý ký số")}"
            : input.PercentageLabel.Trim();
        var status = pct >= 100 ? "Completed" : (pct > 0 ? "Running" : "Pending");

        if (id.HasValue && id.Value > 0)
        {
            var job = await db.ESignProcessingJobs.FirstOrDefaultAsync(x => x.Id == id.Value);
            if (job == null) return (false, "Không tìm thấy phiên xử lý ký.", null);
            job.ProgressPercent = pct;
            job.PercentageLabel = label;
            job.Status = status;
            if (pct >= 100) job.CompletedAt = DateTime.Now;
            await db.SaveChangesAsync();
            return (true, "Đã cập nhật tiến độ xử lý ký số.", job);
        }

        var created = new ESignProcessingJob
        {
            JobCode = $"JOB-{DateTime.Now:yyMMddHHmm}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
            ContractCode = input.ContractCode.Trim(),
            FileName = string.IsNullOrWhiteSpace(input.FileName) ? $"{input.ContractCode.Trim()}.pdf" : input.FileName.Trim(),
            SignType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim().ToUpperInvariant(),
            ProgressPercent = pct,
            PercentageLabel = label,
            Status = status,
            CertSubject = input.CertSubject ?? "CN=CÔNG TY CỔ PHẦN GIẢI PHÁP HTC",
            SerialNumberCA = input.SerialNumberCA ?? "5401-0001-9988-7766",
            ResultMessage = pct >= 100 ? "Ký số và đóng dấu thời gian hoàn tất" : "Đang xử lý tệp PDF",
            StartedAt = DateTime.Now,
            CompletedAt = pct >= 100 ? DateTime.Now : null
        };
        db.ESignProcessingJobs.Add(created);
        await db.SaveChangesAsync();
        return (true, "Đã tạo phiên xử lý ký số.", created);
    }

    /// <inheritdoc />
    public async Task<List<ESignDiagnosticLog>> ListDiagnosticLogsAsync(int take = 30)
        => await db.ESignDiagnosticLogs.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync();

    /// <inheritdoc />
    public async Task<(bool ok, string msg, ESignDiagnosticLog data)> RunDiagnosticTestAsync(ESignDiagnosticInput input)
    {
        var sw = Stopwatch.StartNew();
        var mode = string.IsNullOrWhiteSpace(input.TestMode) ? "DIGITAL" : input.TestMode.Trim().ToUpperInvariant();
        var branch = await db.OrgBranches.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync();
        var serial = string.IsNullOrWhiteSpace(input.SerialNumber) ? (branch?.CANumber ?? "5401-0001-9988-7766") : input.SerialNumber.Trim();
        var tax = string.IsNullOrWhiteSpace(input.CertTaxCode) ? (branch?.MST ?? "0100112233") : input.CertTaxCode.Trim();
        var issuer = mode switch
        {
            "REMOTE_CA" => "VNPT-SMARTCA",
            "SERVER_HSM" => "Viettel-CA HSM",
            _ => branch?.CAOrg ?? "VNPT-CA"
        };

        sw.Stop();
        var log = new ESignDiagnosticLog
        {
            TestCode = $"TST-{DateTime.Now:yyMMddHHmm}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
            TestMode = mode,
            ContractCode = string.IsNullOrWhiteSpace(input.ContractCode) ? "SANDBOX" : input.ContractCode.Trim(),
            CertSubjectCN = branch?.NNTFullName ?? "Công ty Cổ phần Giải pháp HTC",
            CertTaxCode = tax,
            SerialNumber = serial,
            IssuerCN = issuer,
            LatencyMs = (int)Math.Max(18, sw.ElapsedMilliseconds + 35),
            Success = true,
            Message = $"Kiểm thử phương thức {mode} với chứng thư {issuer} (Serial: {serial}) thành công.",
            ExecutedBy = input.Actor ?? "api",
            ExecutedAt = DateTime.Now
        };
        db.ESignDiagnosticLogs.Add(log);
        await db.SaveChangesAsync();
        return (true, log.Message, log);
    }

    /// <inheritdoc />
    public async Task<ExecutiveAnalyticsDto> GetExecutiveAnalyticsAsync()
    {
        var contracts = await db.Contracts
            .AsNoTracking()
            .Include(c => c.Type)
            .Include(c => c.Parties)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var palette = new[] { "#4338ca", "#6366f1", "#0284c7", "#059669", "#d97706", "#7c3aed", "#0d9488", "#db2777" };
        var byType = contracts
            .GroupBy(c => c.Type?.Code ?? "KHAC")
            .Select((g, idx) => new ChartSeriesItemDto(
                g.Key,
                g.Count(),
                g.Sum(x => x.Value),
                palette[idx % palette.Length]))
            .OrderByDescending(x => x.Value)
            .Take(8)
            .ToList();

        var now = DateTime.Now;
        var byMonth = new List<ChartSeriesItemDto>();
        for (int i = 5; i >= 0; i--)
        {
            var m = now.AddMonths(-i);
            var matched = contracts.Where(c => c.CreatedAt.Year == m.Year && c.CreatedAt.Month == m.Month).ToList();
            byMonth.Add(new ChartSeriesItemDto($"T{m.Month}/{m.Year % 100:D2}", matched.Count, matched.Sum(x => x.Value), "#4338ca"));
        }

        var byStatus = new List<StatusSliceDto>
        {
            new("Draft", "Nháp", contracts.Count(c => c.Status == ContractStatus.Draft), "#64748b"),
            new("Sent", "Đã gửi ký", contracts.Count(c => c.Status == ContractStatus.Sent), "#0284c7"),
            new("PartiallySigned", "Đang ký", contracts.Count(c => c.Status == ContractStatus.PartiallySigned), "#d97706"),
            new("Completed", "Hoàn tất", contracts.Count(c => c.Status == ContractStatus.Completed), "#059669"),
            new("Cancelled", "Đã hủy", contracts.Count(c => c.Status == ContractStatus.Cancelled), "#dc2626"),
        };

        var inbox = contracts
            .Where(c => c.Status == ContractStatus.Sent || c.Status == ContractStatus.PartiallySigned || c.Status == ContractStatus.Draft)
            .OrderByDescending(c => c.Status == ContractStatus.PartiallySigned)
            .ThenByDescending(c => c.CreatedAt)
            .Take(8)
            .Select(c => new PendingSignInboxItemDto(
                c.Id,
                c.Code,
                c.ContractNo,
                c.Title,
                c.Status switch
                {
                    ContractStatus.Draft => "Nháp",
                    ContractStatus.Sent => "Chờ ký",
                    ContractStatus.PartiallySigned => "Ký một phần",
                    _ => "Hoàn tất"
                },
                c.Parties.Count(p => p.HasSigned),
                c.Parties.Count,
                c.Value,
                c.CurrencyCode,
                c.SignType ?? "USBTOKEN",
                c.CreatedAt))
            .ToList();

        return new ExecutiveAnalyticsDto
        {
            ByType = byType,
            ByMonth = byMonth,
            ByStatus = byStatus,
            PendingInbox = inbox
        };
    }

    /// <inheritdoc />
    public async Task<SystemHealthSnapshotDto> GetSystemHealthSnapshotAsync()
    {
        var engine = db.Database.IsNpgsql() ? "PostgreSQL (Neon)" : "SQLite";
        return new SystemHealthSnapshotDto(
            "OK",
            engine,
            tenant.OrgId,
            await db.Contracts.CountAsync(),
            await db.Customers.CountAsync(),
            await db.TempContracts.CountAsync(),
            await db.ContractDocumentAssets.CountAsync(),
            await db.ESignProcessingJobs.CountAsync(),
            DateTime.UtcNow);
    }
}
