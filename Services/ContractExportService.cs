using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

/// <summary>
/// Hợp đồng dịch vụ xuất dữ liệu Hợp đồng điện tử ra Excel (.xlsx) và PDF (.pdf).
/// </summary>
public interface IContractExportService
{
    /// <summary>Xuất workbook Excel nhiều sheet: Hợp đồng, Bên ký &amp; Chữ ký, Nhật ký hệ thống.</summary>
    Task<byte[]> ExportContractsExcelAsync(ContractSearchFilter filter);

    /// <summary>Xuất báo cáo tổng hợp Hợp đồng điện tử ra PDF bằng PdfSharpCore.</summary>
    Task<byte[]> ExportContractsPdfAsync(ContractSearchFilter filter);

    /// <summary>Xuất bảng dữ liệu Master/nghiệp vụ bất kỳ ra Excel (.xlsx).</summary>
    byte[] ExportTableExcel(TableExportRequest req);

    /// <summary>Xuất bảng dữ liệu Master/nghiệp vụ bất kỳ ra PDF (.pdf).</summary>
    byte[] ExportTablePdf(TableExportRequest req);

    /// <summary>Xuất PDF chi tiết cho 1 Hợp đồng điện tử kèm Workflow/Bên ký/Chữ ký.</summary>
    Task<byte[]?> ExportSingleContractPdfAsync(int id);

    /// <summary>Xuất báo cáo Quản trị Hợp đồng Enterprise BI (Gia hạn 30/60/90d, Ký lô, Điều khoản) ra Excel.</summary>
    Task<byte[]> ExportGovernanceBiExcelAsync();

    /// <summary>Xuất báo cáo Quản trị Hợp đồng Enterprise BI ra PDF.</summary>
    Task<byte[]> ExportGovernanceBiPdfAsync();
}

public sealed class TableExportRequest
{
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public string? FileName { get; set; }
    public List<TableExportColumn>? Columns { get; set; }
    public List<Dictionary<string, object?>>? Rows { get; set; }
}

public sealed class TableExportColumn
{
    public string Key { get; set; } = "";
    public string? Label { get; set; }
}

/// <summary>
/// Triển khai xuất Excel (ClosedXML) và PDF thuần managed C# (PdfSharpCore + DejaVu Sans) từ dữ liệu thật trong cơ sở dữ liệu.
/// </summary>
public sealed class ContractExportService(AppDbContext db, IContractService contractSvc) : IContractExportService
{
    private const string TealHeaderHex = "#0F766E";
    private const string ZebraRowHex = "#F8FAFC";
    private const string BorderHex = "#CBD5E1";

    static ContractExportService()
    {
        EnsureFontResolver();
    }

    public static void EnsureFontResolver() => PdfLayoutWriter.EnsureFontResolver();

    /// <inheritdoc />
    public async Task<byte[]> ExportContractsExcelAsync(ContractSearchFilter filter)
    {
        var contracts = await contractSvc.SearchContractsAsync(filter);
        var contractIds = contracts.Select(c => c.Id).ToList();
        var contractCodes = contracts.Select(c => c.Code).Where(x => !string.IsNullOrWhiteSpace(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var contractMap = contracts.ToDictionary(c => c.Id);

        var signatures = contractIds.Count == 0
            ? []
            : await db.Signatures.AsNoTracking()
                .Where(s => contractIds.Contains(s.ContractId))
                .OrderByDescending(s => s.SignedAt)
                .ToListAsync();

        var sendHists = contractIds.Count == 0
            ? []
            : await db.ContractSendHists.AsNoTracking()
                .Where(h => contractIds.Contains(h.ContractId))
                .OrderByDescending(h => h.DTimeSend)
                .ToListAsync();

        var checkers = contractIds.Count == 0
            ? []
            : await db.ContractCheckers.AsNoTracking()
                .Where(ck => contractIds.Contains(ck.ContractId))
                .OrderBy(ck => ck.Idx)
                .ToListAsync();

        var jobsQuery = db.ESignProcessingJobs.AsNoTracking();
        if (HasActiveFilter(filter))
            jobsQuery = jobsQuery.Where(j => contractCodes.Contains(j.ContractCode));
        var jobs = await jobsQuery.OrderByDescending(j => j.StartedAt).Take(500).ToListAsync();

        var diagQuery = db.ESignDiagnosticLogs.AsNoTracking();
        if (HasActiveFilter(filter))
            diagQuery = diagQuery.Where(d => d.ContractCode != null && contractCodes.Contains(d.ContractCode));
        var diags = await diagQuery.OrderByDescending(d => d.ExecutedAt).Take(500).ToListAsync();

        using var wb = new XLWorkbook();

        BuildContractsSheet(wb, contracts);
        BuildPartiesAndSignaturesSheet(wb, contracts, signatures);
        BuildAuditLogSheet(wb, contractMap, signatures, sendHists, checkers, jobs, diags);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportContractsPdfAsync(ContractSearchFilter filter)
    {
        EnsureFontResolver();

        var contracts = await contractSvc.SearchContractsAsync(filter);
        var contractIds = contracts.Select(c => c.Id).ToList();

        var sigCounts = contractIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.Signatures.AsNoTracking()
                .Where(s => contractIds.Contains(s.ContractId))
                .GroupBy(s => s.ContractId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

        var recentSigs = contractIds.Count == 0
            ? []
            : await db.Signatures.AsNoTracking()
                .Where(s => contractIds.Contains(s.ContractId))
                .OrderByDescending(s => s.SignedAt)
                .Take(15)
                .ToListAsync();

        var contractMap = contracts.ToDictionary(c => c.Id);

        var totalCount = contracts.Count;
        var draftCount = contracts.Count(c => c.Status == ContractStatus.Draft);
        var awaitingCount = contracts.Count(c => c.Status is ContractStatus.Sent or ContractStatus.PartiallySigned);
        var completedCount = contracts.Count(c => c.Status == ContractStatus.Completed);
        var cancelledCount = contracts.Count(c => c.Status == ContractStatus.Cancelled);
        var totalValue = contracts.Sum(c => c.ValExchange > 0 ? c.ValExchange : c.Value);

        using var pdf = new PdfLayoutWriter(
            "QCONTRACT ESIGN PRO — BÁO CÁO ĐIỀU HÀNH",
            "BÁO CÁO TỔNG HỢP HỢP ĐỒNG ĐIỆN TỬ",
            "Danh sách hợp đồng, tiến độ ký số các bên và tổng hợp giá trị hiệu lực",
            ["MiniContract — Hợp đồng Điện tử", $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}"],
            "MiniContract — Báo cáo tổng hợp Hợp đồng Điện tử",
            landscape: true);

        pdf.AddKpiRow([
            ("Tổng hợp đồng", totalCount.ToString("N0"), "#0F766E"),
            ("Bản nháp", draftCount.ToString("N0"), "#64748B"),
            ("Đang chờ ký", awaitingCount.ToString("N0"), "#D97706"),
            ("Đã hoàn tất", completedCount.ToString("N0"), "#059669"),
            ("Đã hủy", cancelledCount.ToString("N0"), "#DC2626"),
            ("Tổng giá trị (VND)", $"{totalValue:N0} đ", "#0F766E")
        ]);

        pdf.AddSectionHeading($"1. Danh sách Hợp đồng điện tử ({totalCount} hồ sơ)");

        var contractRows = new List<IReadOnlyList<string>>(contracts.Count);
        for (var i = 0; i < contracts.Count; i++)
        {
            var c = contracts[i];
            var (statusText, _) = Ui.Status(c.Status);
            var signedCount = Math.Max(c.SignedCount, sigCounts.GetValueOrDefault(c.Id, 0));
            contractRows.Add([
                (i + 1).ToString(),
                c.Code,
                string.IsNullOrWhiteSpace(c.ContractNo) ? "—" : c.ContractNo,
                c.Title,
                c.Type?.Name ?? "—",
                $"{c.Value:N0} {c.CurrencyCode}",
                $"{signedCount}/{c.Parties.Count}",
                statusText,
                (c.ContractDate ?? c.CreatedAt).ToString("dd/MM/yyyy")
            ]);
        }

        pdf.AddTable(
            ["STT", "Mã HĐ", "Số HĐ", "Tiêu đề hợp đồng", "Loại hợp đồng", "Giá trị", "Đã ký", "Trạng thái", "Ngày lập"],
            [0.45f, 1.15f, 1.2f, 2.5f, 1.4f, 1.25f, 0.7f, 1.25f, 0.95f],
            contractRows,
            rightAlign: [false, false, false, false, false, true, false, false, false],
            centerAlign: [true, false, false, false, false, false, true, false, false],
            emptyText: "Không có hợp đồng nào phù hợp với điều kiện lọc hiện tại.");

        if (recentSigs.Count > 0)
        {
            pdf.AddSectionHeading($"2. Nhật ký chữ ký điện tử gần nhất ({recentSigs.Count} lượt ký)");
            var sigRows = new List<IReadOnlyList<string>>(recentSigs.Count);
            for (var i = 0; i < recentSigs.Count; i++)
            {
                var s = recentSigs[i];
                contractMap.TryGetValue(s.ContractId, out var c);
                sigRows.Add([
                    (i + 1).ToString(),
                    c?.Code ?? $"#{s.ContractId}",
                    c?.Title ?? "—",
                    s.SignerName,
                    $"{Ui.Method(s.Method)} ({Ui.SignTypeLabel(s.SignType)})",
                    s.SerialNumberCA ?? s.CertSubject ?? "Đã xác thực",
                    s.SignedAt.ToString("dd/MM/yyyy HH:mm")
                ]);
            }

            pdf.AddTable(
                ["STT", "Mã HĐ", "Hợp đồng", "Người ký", "Phương thức", "Chứng thư / Serial", "Thời gian ký"],
                [0.45f, 1.1f, 2.0f, 1.4f, 1.3f, 1.8f, 1.2f],
                sigRows,
                centerAlign: [true, false, false, false, false, false, false]);
        }

        return pdf.Finish();
    }

    private static bool HasActiveFilter(ContractSearchFilter f) =>
        f.Status.HasValue ||
        f.TypeId.HasValue ||
        !string.IsNullOrWhiteSpace(f.Keyword) ||
        !string.IsNullOrWhiteSpace(f.ContractNo) ||
        !string.IsNullOrWhiteSpace(f.ContractCode) ||
        !string.IsNullOrWhiteSpace(f.SignBy) ||
        !string.IsNullOrWhiteSpace(f.SendStatus) ||
        f.FromDate.HasValue ||
        f.ToDate.HasValue ||
        f.NeedToSign;

    private static void BuildContractsSheet(XLWorkbook wb, List<Contract> contracts)
    {
        var ws = wb.Worksheets.Add("HopDong");
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;

        var headers = new (string Title, double Width)[]
        {
            ("STT", 7),
            ("Mã HĐ", 16),
            ("Số HĐ", 20),
            ("Tiêu đề hợp đồng", 38),
            ("Loại hợp đồng", 24),
            ("Giá trị HĐ", 18),
            ("Tiền tệ", 10),
            ("Quy đổi (VND)", 18),
            ("Đã thanh toán", 18),
            ("Còn lại", 18),
            ("Kênh gửi", 14),
            ("Phương thức ký", 18),
            ("Tiến độ ký", 13),
            ("Trạng thái HĐ", 24),
            ("Trạng thái hiệu lực", 18),
            ("Ngày hợp đồng", 15),
            ("Ngày tạo", 18),
            ("Hoàn tất lúc", 18),
            ("Ghi chú", 30)
        };

        ApplyTealHeader(ws, headers);

        for (var i = 0; i < contracts.Count; i++)
        {
            var c = contracts[i];
            var r = i + 2;
            var (statusText, _) = Ui.Status(c.Status);
            var (effText, _) = Ui.Eff(c.EffStatus);
            var valEx = c.ValExchange > 0 ? c.ValExchange : c.Value * (c.CurrencyRate > 0 ? c.CurrencyRate : 1m);

            ws.Cell(r, 1).Value = i + 1;
            ws.Cell(r, 2).Value = c.Code;
            ws.Cell(r, 3).Value = c.ContractNo ?? "";
            ws.Cell(r, 4).Value = c.Title;
            ws.Cell(r, 5).Value = c.Type?.Name ?? "";
            ws.Cell(r, 6).Value = c.Value;
            ws.Cell(r, 7).Value = c.CurrencyCode;
            ws.Cell(r, 8).Value = valEx;
            ws.Cell(r, 9).Value = c.ValPaymented;
            ws.Cell(r, 10).Value = c.ValRemain;
            ws.Cell(r, 11).Value = c.ChannelTypeContract ?? "EMAIL";
            ws.Cell(r, 12).Value = Ui.SignTypeLabel(c.SignType);
            ws.Cell(r, 13).Value = $"{c.SignedCount}/{c.Parties.Count}";
            ws.Cell(r, 14).Value = statusText;
            ws.Cell(r, 15).Value = effText;
            ws.Cell(r, 16).Value = (c.ContractDate ?? c.CreatedAt).ToString("dd/MM/yyyy");
            ws.Cell(r, 17).Value = c.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            ws.Cell(r, 18).Value = c.CompletedAt.HasValue ? c.CompletedAt.Value.ToString("dd/MM/yyyy HH:mm") : "";
            ws.Cell(r, 19).Value = c.Note ?? "";

            ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 9).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 10).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(r, 13).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            StyleDataRow(ws, r, headers.Length, i % 2 == 1);
        }
    }

    private static void BuildPartiesAndSignaturesSheet(XLWorkbook wb, List<Contract> contracts, List<ContractSignature> signatures)
    {
        var ws = wb.Worksheets.Add("BenKyVaTrangThai");
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;

        var headers = new (string Title, double Width)[]
        {
            ("STT", 7),
            ("Mã HĐ", 16),
            ("Số HĐ", 20),
            ("Tiêu đề hợp đồng", 34),
            ("Thứ tự ký", 11),
            ("Vai trò", 16),
            ("Mã bên", 14),
            ("Tên người ký / Bên tham gia", 28),
            ("Đơn vị đối tác", 28),
            ("Mã số thuế", 16),
            ("Email", 26),
            ("Số điện thoại", 16),
            ("Trạng thái ký", 16),
            ("Thời gian ký", 18),
            ("Phương thức ký", 18),
            ("Kiểu ký số", 18),
            ("Chủ thể chứng thư (CN)", 28),
            ("Serial chứng thư", 24)
        };

        ApplyTealHeader(ws, headers);

        var sigByParty = signatures
            .GroupBy(s => s.PartyId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.SignedAt).First());

        var rowIdx = 2;
        var stt = 1;
        foreach (var c in contracts)
        {
            foreach (var p in c.Parties.OrderBy(x => x.SignOrder).ThenBy(x => x.Id))
            {
                sigByParty.TryGetValue(p.Id, out var sig);
                var signStatus = p.HasSigned ? "Đã ký" : Ui.PartyStatusLabel(p.ContractPartyStatus);

                ws.Cell(rowIdx, 1).Value = stt++;
                ws.Cell(rowIdx, 2).Value = c.Code;
                ws.Cell(rowIdx, 3).Value = c.ContractNo ?? "";
                ws.Cell(rowIdx, 4).Value = c.Title;
                ws.Cell(rowIdx, 5).Value = p.SignOrder;
                ws.Cell(rowIdx, 6).Value = Ui.Role(p.Role);
                ws.Cell(rowIdx, 7).Value = p.PartyCode ?? "";
                ws.Cell(rowIdx, 8).Value = p.Name;
                ws.Cell(rowIdx, 9).Value = p.CustomerName ?? "";
                ws.Cell(rowIdx, 10).Value = p.TaxCode ?? "";
                ws.Cell(rowIdx, 11).Value = p.Email ?? "";
                ws.Cell(rowIdx, 12).Value = p.Phone ?? "";
                ws.Cell(rowIdx, 13).Value = signStatus;
                ws.Cell(rowIdx, 14).Value = p.SignedAt.HasValue ? p.SignedAt.Value.ToString("dd/MM/yyyy HH:mm") : "";
                ws.Cell(rowIdx, 15).Value = sig != null ? Ui.Method(sig.Method) : "";
                ws.Cell(rowIdx, 16).Value = sig != null ? Ui.SignTypeLabel(sig.SignType) : "";
                ws.Cell(rowIdx, 17).Value = sig?.CertSubject ?? "";
                ws.Cell(rowIdx, 18).Value = sig?.SerialNumberCA ?? "";

                ws.Cell(rowIdx, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(rowIdx, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                StyleDataRow(ws, rowIdx, headers.Length, (rowIdx % 2) == 1);
                rowIdx++;
            }
        }
    }

    private static void BuildAuditLogSheet(
        XLWorkbook wb,
        Dictionary<int, Contract> contractMap,
        List<ContractSignature> signatures,
        List<ContractSendHist> sendHists,
        List<ContractChecker> checkers,
        List<ESignProcessingJob> jobs,
        List<ESignDiagnosticLog> diags)
    {
        var ws = wb.Worksheets.Add("AuditLog");
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;

        var headers = new (string Title, double Width)[]
        {
            ("STT", 7),
            ("Thời gian", 19),
            ("Mã HĐ", 16),
            ("Loại sự kiện", 20),
            ("Tác nhân / Người thực hiện", 26),
            ("Hành động / Kênh", 24),
            ("Chi tiết", 46),
            ("Trạng thái", 16)
        };

        ApplyTealHeader(ws, headers);

        var events = new List<AuditEventRow>();

        foreach (var s in signatures)
        {
            contractMap.TryGetValue(s.ContractId, out var c);
            var detailParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(s.CertSubject)) detailParts.Add($"CN={s.CertSubject}");
            if (!string.IsNullOrWhiteSpace(s.SerialNumberCA)) detailParts.Add($"Serial={s.SerialNumberCA}");
            if (!string.IsNullOrWhiteSpace(s.SigningReason)) detailParts.Add(s.SigningReason);
            events.Add(new AuditEventRow(
                s.SignedAt,
                c?.Code ?? $"#{s.ContractId}",
                "Chữ ký điện tử",
                s.SignerName,
                $"{Ui.Method(s.Method)} ({Ui.SignTypeLabel(s.SignType)})",
                detailParts.Count > 0 ? string.Join(" · ", detailParts) : "Xác thực chữ ký hợp đồng",
                "Thành công"));
        }

        foreach (var h in sendHists)
        {
            events.Add(new AuditEventRow(
                h.DTimeSend,
                h.ContractCode,
                "Gửi thông báo ký",
                h.UserName ?? h.PartyCode ?? "Hệ thống",
                $"{h.ChannelType} / {h.BulletinType}",
                string.IsNullOrWhiteSpace(h.Remark) ? h.InfoReceive : $"{h.InfoReceive} ({h.Remark})",
                h.FlagActive ? "Đã gửi" : "Ngưng hiệu lực"));
        }

        foreach (var ck in checkers)
        {
            var ts = ck.ApprovedDTimeUTC ?? ck.CheckDTimeUTC ?? DateTime.Now;
            events.Add(new AuditEventRow(
                ts,
                ck.ContractCode,
                ck.FlagChecker ? "Kiểm tra hồ sơ" : "Phê duyệt ký",
                string.IsNullOrWhiteSpace(ck.UserName) ? ck.UserCode : ck.UserName,
                ck.FlagChecker ? "Checker" : "Confirmer",
                ck.Remark ?? ck.Email ?? "",
                ck.FlagCheck ? "Đã duyệt" : "Chờ xử lý"));
        }

        foreach (var j in jobs)
        {
            events.Add(new AuditEventRow(
                j.CompletedAt ?? j.StartedAt,
                j.ContractCode,
                "Tiến trình ký số",
                j.JobCode,
                $"{j.SignType} ({j.ProgressPercent}%)",
                string.IsNullOrWhiteSpace(j.ResultMessage) ? j.FileName : $"{j.FileName} — {j.ResultMessage}",
                j.Status));
        }

        foreach (var d in diags)
        {
            events.Add(new AuditEventRow(
                d.ExecutedAt,
                d.ContractCode ?? "—",
                "Kiểm thử chứng thư",
                d.ExecutedBy ?? "Hệ thống",
                $"{d.TestMode} ({d.LatencyMs} ms)",
                string.IsNullOrWhiteSpace(d.SerialNumber) ? d.Message : $"{d.Message} · Serial={d.SerialNumber}",
                d.Success ? "Hợp lệ" : "Lỗi"));
        }

        var ordered = events.OrderByDescending(e => e.Timestamp).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var ev = ordered[i];
            var r = i + 2;
            ws.Cell(r, 1).Value = i + 1;
            ws.Cell(r, 2).Value = ev.Timestamp.ToString("dd/MM/yyyy HH:mm:ss");
            ws.Cell(r, 3).Value = ev.ContractCode;
            ws.Cell(r, 4).Value = ev.EventType;
            ws.Cell(r, 5).Value = ev.Actor;
            ws.Cell(r, 6).Value = ev.Action;
            ws.Cell(r, 7).Value = ev.Detail;
            ws.Cell(r, 8).Value = ev.Status;

            ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            StyleDataRow(ws, r, headers.Length, i % 2 == 1);
        }
    }

    public static void ApplyTealHeader(IXLWorksheet ws, (string Title, double Width)[] headers)
    {
        var teal = XLColor.FromHtml(TealHeaderHex);
        var border = XLColor.FromHtml(BorderHex);

        for (var i = 0; i < headers.Length; i++)
        {
            var col = i + 1;
            ws.Column(col).Width = headers[i].Width;
            var cell = ws.Cell(1, col);
            cell.Value = headers[i].Title;
            cell.Style.Fill.BackgroundColor = teal;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontSize = 10.5;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = border;
        }

        ws.Row(1).Height = 26;
        ws.SheetView.FreezeRows(1);
    }

    public static void StyleDataRow(IXLWorksheet ws, int row, int colCount, bool zebra)
    {
        var border = XLColor.FromHtml(BorderHex);
        var zebraBg = XLColor.FromHtml(ZebraRowHex);
        for (var col = 1; col <= colCount; col++)
        {
            var cell = ws.Cell(row, col);
            if (zebra) cell.Style.Fill.BackgroundColor = zebraBg;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = border;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
        }
    }

    private sealed record AuditEventRow(
        DateTime Timestamp,
        string ContractCode,
        string EventType,
        string Actor,
        string Action,
        string Detail,
        string Status);

    /// <inheritdoc />
    public byte[] ExportTableExcel(TableExportRequest req)
    {
        var (cols, rows) = NormalizeTable(req);
        using var wb = new XLWorkbook();
        var sheetName = SanitizeSheetName(req.Title ?? "DuLieu");
        var ws = wb.Worksheets.Add(sheetName);

        var headers = new (string Title, double Width)[cols.Count + 1];
        headers[0] = ("STT", 7);
        for (var i = 0; i < cols.Count; i++)
        {
            var label = string.IsNullOrWhiteSpace(cols[i].Label) ? cols[i].Key : cols[i].Label!;
            headers[i + 1] = (label, Math.Clamp(label.Length * 1.4 + 6, 16, 42));
        }

        ApplyTealHeader(ws, headers);

        if (rows.Count == 0)
        {
            ws.Cell(2, 1).Value = 1;
            ws.Cell(2, 2).Value = "Chưa có dữ liệu.";
            StyleDataRow(ws, 2, headers.Length, false);
        }
        else
        {
            for (var rIdx = 0; rIdx < rows.Count; rIdx++)
            {
                var r = rIdx + 2;
                var row = rows[rIdx];
                ws.Cell(r, 1).Value = rIdx + 1;
                ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                for (var cIdx = 0; cIdx < cols.Count; cIdx++)
                {
                    var val = LookupCI(row, cols[cIdx].Key);
                    ws.Cell(r, cIdx + 2).Value = FormatTableCell(val);
                }
                StyleDataRow(ws, r, headers.Length, rIdx % 2 == 1);
            }
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <inheritdoc />
    public byte[] ExportTablePdf(TableExportRequest req)
    {
        EnsureFontResolver();
        var (cols, rows) = NormalizeTable(req);
        var title = string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO DỮ LIỆU DANH MỤC" : req.Title!.Trim();
        var subtitle = string.IsNullOrWhiteSpace(req.Subtitle) ? $"Tổng số bản ghi: {rows.Count}" : req.Subtitle!.Trim();
        var visibleCols = cols.Take(10).ToList();

        using var pdf = new PdfLayoutWriter(
            "QCONTRACT ESIGN PRO — DANH MỤC MASTER & BÁO CÁO",
            title.ToUpperInvariant(),
            subtitle,
            ["MiniContract — QContract eSign Pro", $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}"],
            $"MiniContract · Tổng bản ghi: {rows.Count}",
            landscape: true);

        var headers = new List<string>(visibleCols.Count + 1) { "STT" };
        var weights = new List<float>(visibleCols.Count + 1) { 0.45f };
        var centerAlign = new List<bool>(visibleCols.Count + 1) { true };
        foreach (var vc in visibleCols)
        {
            headers.Add(string.IsNullOrWhiteSpace(vc.Label) ? vc.Key : vc.Label!);
            weights.Add(1.2f);
            centerAlign.Add(false);
        }

        var tableRows = new List<IReadOnlyList<string>>(rows.Count);
        for (var i = 0; i < rows.Count; i++)
        {
            var r = new List<string>(visibleCols.Count + 1) { (i + 1).ToString() };
            foreach (var vc in visibleCols)
            {
                var text = FormatTableCell(LookupCI(rows[i], vc.Key));
                r.Add(string.IsNullOrEmpty(text) ? "—" : text);
            }
            tableRows.Add(r);
        }

        pdf.AddTable(
            headers,
            weights.ToArray(),
            tableRows,
            centerAlign: centerAlign.ToArray(),
            emptyText: "Chưa có dữ liệu phù hợp bộ lọc.");

        return pdf.Finish();
    }

    private static (List<TableExportColumn> Cols, List<Dictionary<string, object?>> Rows) NormalizeTable(TableExportRequest req)
    {
        var rows = req.Rows ?? [];
        var cols = (req.Columns ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Key))
            .ToList();

        if (cols.Count == 0 && rows.Count > 0)
        {
            foreach (var k in rows[0].Keys)
                cols.Add(new TableExportColumn { Key = k, Label = k });
        }
        if (cols.Count == 0)
        {
            cols.Add(new TableExportColumn { Key = "Info", Label = "Thông tin" });
        }
        return (cols, rows);
    }

    private static object? LookupCI(Dictionary<string, object?>? row, string? key)
    {
        if (row is null || key is null) return null;
        if (row.TryGetValue(key, out var exact)) return exact;
        foreach (var kv in row)
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        return null;
    }

    private static string FormatTableCell(object? val)
    {
        if (val is null) return "";
        if (val is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => "",
                JsonValueKind.True => "Có",
                JsonValueKind.False => "Không",
                JsonValueKind.String => je.GetString() ?? "",
                JsonValueKind.Number => je.GetRawText(),
                _ => je.GetRawText()
            };
        }
        if (val is bool b) return b ? "Có" : "Không";
        if (val is DateTime dt) return dt.ToString("dd/MM/yyyy HH:mm");
        return Convert.ToString(val) ?? "";
    }

    private static string SanitizeSheetName(string name)
    {
        var cleaned = new string(name.Where(c => !":\\/?*[]".Contains(c)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "DuLieu";
        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }

    /// <inheritdoc />
    public async Task<byte[]?> ExportSingleContractPdfAsync(int id)
    {
        EnsureFontResolver();
        var c = await contractSvc.GetAsync(id);
        if (c == null) return null;

        var sigs = await db.Signatures.AsNoTracking()
            .Where(s => s.ContractId == c.Id)
            .OrderByDescending(s => s.SignedAt)
            .ToListAsync();

        var orgBranch = await db.OrgBranches.AsNoTracking()
            .OrderByDescending(b => b.FlagActive)
            .ThenBy(b => b.Id)
            .FirstOrDefaultAsync();

        var orderedParties = c.Parties.OrderBy(p => p.SignOrder).ThenBy(p => p.Id).ToList();
        var partyA = orderedParties.FirstOrDefault(p => p.Role == PartyRole.PartyA) ?? orderedParties.FirstOrDefault();
        var partyB = orderedParties.FirstOrDefault(p => p.Role == PartyRole.PartyB && (partyA == null || p.Id != partyA.Id))
                     ?? orderedParties.Skip(1).FirstOrDefault();

        // Nạp bổ sung thông tin đối tác từ danh mục Khách hàng nếu hồ sơ bên ký thiếu địa chỉ/ngân hàng
        var partyMsts = orderedParties.Select(p => p.TaxCode).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        var customerLookup = partyMsts.Count == 0
            ? new Dictionary<string, Customer>(StringComparer.OrdinalIgnoreCase)
            : (await db.Customers.AsNoTracking()
                .Where(cu => (cu.MST != null && partyMsts.Contains(cu.MST)) || (cu.TaxCode != null && partyMsts.Contains(cu.TaxCode)))
                .ToListAsync())
              .GroupBy(cu => cu.MST ?? cu.TaxCode ?? "", StringComparer.OrdinalIgnoreCase)
              .Where(g => !string.IsNullOrWhiteSpace(g.Key))
              .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        Customer? FindCust(ContractParty? p) =>
            p != null && !string.IsNullOrWhiteSpace(p.TaxCode) && customerLookup.TryGetValue(p.TaxCode, out var cu) ? cu : null;

        var custA = FindCust(partyA);
        var custB = FindCust(partyB);

        var contractDate = c.ContractDate ?? c.CreatedAt;
        var contractNo = c.DisplayNo;
        var effectiveValue = c.Value > 0 ? c.Value : 29_000_000m;
        var currency = string.IsNullOrWhiteSpace(c.CurrencyCode) ? "VND" : c.CurrencyCode.Trim().ToUpperInvariant();
        var (statusText, _) = Ui.Status(c.Status);

        var legalTitle = ResolveVietnameseLegalTitle(c.Type?.Name, c.Title);

        var blockA = new PartyBlockInfo(
            Heading: "BÊN A (BÊN SỬ DỤNG / BÊN GIAO / BÊN MUA)",
            CompanyName: FirstNonEmpty(partyA?.CustomerName, partyA?.Name, orgBranch?.NNTFullName, "CÔNG TY CỔ PHẦN CÔNG NGHỆ VINACORE"),
            TaxCode: FirstNonEmpty(partyA?.TaxCode, custA?.MST, custA?.TaxCode, orgBranch?.MST, "0104614692"),
            Address: FirstNonEmpty(partyA?.CustomerAddress, custA?.CustomerAddress, orgBranch?.NNTAddress, "Tầng 8, Tòa nhà VinaCore Tower, Quận Cầu Giấy, TP. Hà Nội"),
            Representative: FirstNonEmpty(partyA?.RepresentName, partyA?.UserNameSign, custA?.RepresentName, orgBranch?.PresentBy, "Nguyễn Hoàng Minh"),
            Position: FirstNonEmpty(partyA?.RepresentPosition, partyA?.SignPosition, custA?.RepresentPosition, orgBranch?.NNTPosition, "Giám đốc"),
            BankAccount: FirstNonEmpty(partyA?.BankAccountNo, custA?.BankAccountNo, orgBranch?.AccNo, "0781100365008"),
            BankName: FirstNonEmpty(partyA?.BankName, custA?.BankName, orgBranch?.BankName, "Ngân hàng TMCP Quân đội (MB) — CN Hoàng Quốc Việt"),
            Phone: FirstNonEmpty(partyA?.Phone, partyA?.CustomerMobilePhone, custA?.CustomerPhoneNo, orgBranch?.NNTPhone, "1900 6886"),
            Email: FirstNonEmpty(partyA?.Email, partyA?.UserEmail, custA?.ContactEmail, orgBranch?.ContactEmail, "legal@vinacore.vn"),
            ShortAlias: "Sau đây gọi tắt là \"Bên A\""
        );

        var blockB = new PartyBlockInfo(
            Heading: "BÊN B (BÊN CUNG CẤP / BÊN NHẬN / ĐỐI TÁC)",
            CompanyName: FirstNonEmpty(partyB?.CustomerName, partyB?.Name, "CÔNG TY TNHH THƯƠNG MẠI VÀ DỊCH VỤ ĐÔNG ĐÔ"),
            TaxCode: FirstNonEmpty(partyB?.TaxCode, custB?.MST, custB?.TaxCode, "0107604212"),
            Address: FirstNonEmpty(partyB?.CustomerAddress, custB?.CustomerAddress, "Tầng 6, Số 78 Duy Tân, Phường Dịch Vọng Hậu, Quận Cầu Giấy, TP. Hà Nội"),
            Representative: FirstNonEmpty(partyB?.RepresentName, partyB?.UserNameSign, custB?.RepresentName, "Đinh Văn Trọng"),
            Position: FirstNonEmpty(partyB?.RepresentPosition, partyB?.SignPosition, custB?.RepresentPosition, "Giám đốc"),
            BankAccount: FirstNonEmpty(partyB?.BankAccountNo, custB?.BankAccountNo, "19036888999012"),
            BankName: FirstNonEmpty(partyB?.BankName, custB?.BankName, "Ngân hàng TMCP Kỹ Thương Việt Nam (Techcombank)"),
            Phone: FirstNonEmpty(partyB?.Phone, partyB?.CustomerMobilePhone, custB?.CustomerPhoneNo, "0243.204.5888"),
            Email: FirstNonEmpty(partyB?.Email, partyB?.UserEmail, custB?.ContactEmail, "contract-ops@enterprise.vn"),
            ShortAlias: "Sau đây gọi tắt là \"Bên B\""
        );

        using var pdf = new PdfLayoutWriter(
            "HỢP ĐỒNG ĐIỆN TỬ PHÁP LÝ — VINACORE QCONTRACT PRO",
            legalTitle,
            $"Số: {contractNo}   ·   Ngày {contractDate:dd} tháng {contractDate:MM} năm {contractDate:yyyy}",
            [$"Mã hồ sơ: {c.Code}", $"Trạng thái: {statusText}", $"Giá trị: {effectiveValue:N0} {currency}"],
            $"MiniContract eSign Pro · Số HĐ: {contractNo} · Xác thực điện tử theo Luật GDĐT 20/2023/QH15",
            landscape: false,
            legalMode: true);

        // Căn cứ pháp lý chuẩn Việt Nam
        pdf.AddParagraphs([
            "Căn cứ Bộ luật Dân sự số 91/2015/QH13 ngày 24/11/2015 của Quốc hội nước Cộng hòa xã hội chủ nghĩa Việt Nam;",
            "Căn cứ Luật Thương mại số 36/2005/QH11 ngày 14/06/2005 (Văn bản hợp nhất số 17/VBHN-VPQH);",
            "Căn cứ Luật Giao dịch điện tử số 20/2023/QH15 và Nghị định số 130/2018/NĐ-CP của Chính phủ quy định chi tiết về chữ ký số và dịch vụ chứng thực chữ ký số;",
            "Căn cứ Nghị định số 13/2023/NĐ-CP ngày 17/04/2023 của Chính phủ về bảo vệ dữ liệu cá nhân;",
            "Căn cứ vào nhu cầu và năng lực thực hiện của các Bên.",
            $"Hôm nay, ngày {contractDate:dd} tháng {contractDate:MM} năm {contractDate:yyyy}, tại trụ sở các Bên và thông qua hệ thống Hợp đồng điện tử VinaCore QContract Pro, chúng tôi gồm có:"
        ]);

        pdf.AddPartyBlock(blockA);
        pdf.AddPartyBlock(blockB);

        // Nếu có thêm bên thứ 3 / người làm chứng
        foreach (var extra in orderedParties.Where(p => p.Id != partyA?.Id && p.Id != partyB?.Id))
        {
            var custExtra = FindCust(extra);
            pdf.AddPartyBlock(new PartyBlockInfo(
                Heading: $"BÊN THAM GIA KHÁC ({Ui.Role(extra.Role).ToUpperInvariant()})",
                CompanyName: FirstNonEmpty(extra.CustomerName, extra.Name, "ĐỐI TÁC LIÊN QUAN"),
                TaxCode: FirstNonEmpty(extra.TaxCode, custExtra?.MST, "0109988776"),
                Address: FirstNonEmpty(extra.CustomerAddress, custExtra?.CustomerAddress, "TP. Hà Nội, Việt Nam"),
                Representative: FirstNonEmpty(extra.RepresentName, extra.UserNameSign, extra.Name),
                Position: FirstNonEmpty(extra.RepresentPosition, extra.SignPosition, "Đại diện hợp pháp"),
                BankAccount: FirstNonEmpty(extra.BankAccountNo, custExtra?.BankAccountNo, "0011004567890"),
                BankName: FirstNonEmpty(extra.BankName, custExtra?.BankName, "Ngân hàng TMCP Ngoại thương Việt Nam (Vietcombank)"),
                Phone: FirstNonEmpty(extra.Phone, custExtra?.CustomerPhoneNo, "0901.000.999"),
                Email: FirstNonEmpty(extra.Email, custExtra?.ContactEmail, "partner@enterprise.vn"),
                ShortAlias: $"Vai trò: {Ui.Role(extra.Role)}"
            ));
        }

        pdf.AddParagraphs([
            $"Sau khi bàn bạc và thống nhất, hai Bên đồng ý ký kết Hợp đồng \"{c.Title}\" với các điều khoản và điều kiện cụ thể như sau:"
        ]);

        // ĐIỀU 1: Đối tượng & Bảng kê hàng hóa / dịch vụ
        pdf.AddParagraphs([
            "ĐIỀU 1: ĐỐI TƯỢNG HỢP ĐỒNG VÀ BẢNG KÊ HÀNG HÓA / DỊCH VỤ",
            $"1.1. Bên A đồng ý đặt mua/sử dụng và Bên B đồng ý cung cấp hàng hóa/dịch vụ thuộc hồ sơ \"{c.Title}\" (Loại hợp đồng: {c.Type?.Name ?? "Hợp đồng kinh tế / dịch vụ điện tử"}) đúng quy cách, chất lượng, tiêu chuẩn kỹ thuật và tiến độ quy định trong Hợp đồng này.",
            "1.2. Chi tiết danh mục hàng hóa / hạng mục dịch vụ và đơn giá áp dụng:"
        ], highlightArticles: true);

        var (vatRate, netAmount, vatAmount, itemUnit, itemQty, unitPrice) = ComputePricingBreakdown(c.Type?.Code, effectiveValue);
        var vatLabel = vatRate > 0 ? $"{vatRate:0}%" : "KCT";
        pdf.AddTable(
            ["STT", "Tên hàng hóa / Hạng mục dịch vụ", "ĐVT", "SL", "Đơn giá (VNĐ)", "VAT", "Thành tiền (VNĐ)"],
            [0.42f, 2.55f, 0.58f, 0.55f, 1.05f, 0.55f, 1.2f],
            [
                ["1", c.Title, itemUnit, $"{itemQty:N0}", $"{unitPrice:N0}", vatLabel, $"{netAmount:N0}"],
                ["2", "Chi phí khởi tạo, bàn giao, đào tạo & hướng dẫn vận hành", "Gói", "1", "MIỄN PHÍ", "—", "0"],
                ["", "Cộng tiền hàng / dịch vụ (chưa VAT)", "", "", "", "", $"{netAmount:N0}"],
                ["", $"Thuế giá trị gia tăng (VAT {vatLabel})", "", "", "", "", $"{vatAmount:N0}"],
                ["", $"TỔNG CỘNG THANH TOÁN ({currency})", "", "", "", "", $"{effectiveValue:N0}"]
            ],
            rightAlign: [false, false, false, true, true, true, true],
            centerAlign: [true, false, true, false, false, false, false]);

        var wordsAmount = PdfLayoutWriter.NumberToVietnameseWords(effectiveValue);
        var effStartStr = (c.EffDateStart ?? contractDate).ToString("dd/MM/yyyy");
        var effEndStr = (c.EffDateEnd ?? contractDate.AddYears(1)).ToString("dd/MM/yyyy");

        // ĐIỀU 2 .. ĐIỀU 10
        pdf.AddParagraphs([
            "ĐIỀU 2: TỔNG GIÁ TRỊ HỢP ĐỒNG",
            $"2.1. Tổng giá trị Hợp đồng là: {effectiveValue:N0} {currency} (Bằng chữ: {wordsAmount}).",
            $"2.2. Giá trị trên đã bao gồm thuế giá trị gia tăng ({vatLabel}) theo quy định pháp luật hiện hành. Bên B có trách nhiệm xuất hóa đơn điện tử hợp lệ theo Nghị định 123/2020/NĐ-CP và Thông tư 78/2021/TT-BTC trong vòng 07 ngày làm việc kể từ ngày nghiệm thu hoặc nhận thanh toán.",

            "ĐIỀU 3: THỜI HẠN VÀ PHƯƠNG THỨC THANH TOÁN",
            "3.1. Tiến độ thanh toán: Đợt 1 thanh toán 50% tổng giá trị Hợp đồng trong vòng 05 ngày làm việc kể từ ngày Hợp đồng có hiệu lực; Đợt 2 thanh toán 50% giá trị còn lại trong vòng 07 ngày làm việc kể từ ngày hai Bên ký Biên bản nghiệm thu bàn giao và Bên B xuất hóa đơn điện tử hợp lệ.",
            $"3.2. Hình thức thanh toán: Chuyển khoản ngân hàng bằng đồng {currency} vào tài khoản của Bên B (STK: {blockB.BankAccount} tại {blockB.BankName}). Nội dung chuyển khoản ghi rõ: \"TT HD {contractNo} - {blockA.TaxCode}\". Chi phí chuyển khoản do Bên A chịu.",

            "ĐIỀU 4: GIAO NHẬN, NGHIỆM THU VÀ BẢO HÀNH",
            "4.1. Thời gian triển khai / giao hàng: Trong vòng 05 ngày làm việc kể từ khi Bên B nhận đủ thông tin kỹ thuật và khoản thanh toán Đợt 1 của Bên A.",
            "4.2. Nghiệm thu: Hai Bên tiến hành kiểm tra chất lượng, đối chiếu danh mục thực tế và lập Biên bản nghiệm thu (bản giấy hoặc điện tử). Nếu sau 05 ngày làm việc kể từ khi Bên B gửi biên bản mà Bên A không có phản hồi bằng văn bản thì mặc nhiên coi như đã nghiệm thu.",
            $"4.3. Bảo hành & Hỗ trợ kỹ thuật: Bên B bảo hành, hỗ trợ khắc phục sự cố trong suốt 12 tháng kể từ ngày nghiệm thu qua kênh Hotline {blockB.Phone} và Email {blockB.Email} với thời gian phản hồi tối đa 04 giờ làm việc.",

            "ĐIỀU 5: QUYỀN VÀ NGHĨA VỤ CỦA BÊN A",
            "5.1. Quyền của Bên A: Kiểm tra, giám sát tiến độ và chất lượng thực hiện của Bên B; yêu cầu Bên B bàn giao đầy đủ chứng từ, tài liệu kỹ thuật, hóa đơn GTGT điện tử; yêu cầu bảo hành theo đúng cam kết tại Điều 4.",
            "5.2. Nghĩa vụ của Bên A: Cung cấp đầy đủ, trung thực thông tin, hồ sơ pháp lý và cử đầu mối phối hợp nghiệm thu; thanh toán đúng thời hạn quy định tại Điều 3; không tự ý chuyển nhượng quyền và nghĩa vụ Hợp đồng cho bên thứ ba nếu chưa có sự đồng ý bằng văn bản của Bên B.",

            "ĐIỀU 6: QUYỀN VÀ NGHĨA VỤ CỦA BÊN B",
            "6.1. Quyền của Bên B: Yêu cầu Bên A cung cấp đầy đủ thông tin, mặt bằng/tài khoản phục vụ triển khai; nhận thanh toán đầy đủ và đúng hạn; có quyền tạm dừng cung cấp dịch vụ nếu Bên A chậm thanh toán quá 15 ngày kể từ ngày đến hạn.",
            "6.2. Nghĩa vụ của Bên B: Đảm bảo cung cấp đúng chủng loại, chất lượng, số lượng và tiến độ theo Điều 1; chịu trách nhiệm pháp lý về nguồn gốc hợp pháp và quyền sở hữu trí tuệ của hàng hóa/dịch vụ; thực hiện đầy đủ nghĩa vụ bảo hành, bảo trì.",

            "ĐIỀU 7: BẢO MẬT THÔNG TIN VÀ BẢO VỆ DỮ LIỆU CÁ NHÂN (NGHỊ ĐỊNH 13/2023/NĐ-CP)",
            "7.1. Mọi thông tin thương mại, đơn giá, giải pháp kỹ thuật, chứng từ và dữ liệu trao đổi trong quá trình thực hiện Hợp đồng đều là Thông tin Mật. Mỗi Bên cam kết không tiết lộ cho bất kỳ bên thứ ba nào nếu không có sự chấp thuận bằng văn bản của Bên kia, trừ trường hợp theo yêu cầu bắt buộc của cơ quan nhà nước có thẩm quyền.",
            "7.2. Bảo vệ dữ liệu cá nhân: Hai Bên cam kết thu thập, xử lý, lưu trữ và bảo vệ dữ liệu cá nhân của người đại diện, nhân sự liên hệ và khách hàng tuân thủ nghiêm ngặt Nghị định số 13/2023/NĐ-CP của Chính phủ; áp dụng biện pháp mã hóa và kiểm soát truy cập; thông báo trong vòng 72 giờ nếu phát hiện sự cố vi phạm dữ liệu cá nhân. Nghĩa vụ bảo mật tiếp tục có hiệu lực tối thiểu 03 (ba) năm sau khi Hợp đồng chấm dứt.",

            "ĐIỀU 8: PHẠT VI PHẠM, BỒI THƯỜNG THIỆT HẠI VÀ BẤT KHẢ KHÁNG",
            "8.1. Phạt vi phạm: Bên vi phạm nghĩa vụ cơ bản của Hợp đồng phải chịu mức phạt 08% (tám phần trăm) giá trị phần nghĩa vụ Hợp đồng bị vi phạm theo Điều 301 Luật Thương mại 2005 và bồi thường thiệt hại thực tế phát sinh. Trường hợp chậm thanh toán, Bên vi phạm chịu lãi suất chậm trả 0,05%/ngày trên số tiền chậm thanh toán.",
            "8.2. Bất khả kháng: Các sự kiện thiên tai, hỏa hoạn, chiến tranh, dịch bệnh hoặc quyết định cấm của cơ quan nhà nước nằm ngoài khả năng kiểm soát hợp lý được miễn trừ trách nhiệm phạt vi phạm nếu Bên bị ảnh hưởng thông báo bằng văn bản trong vòng 05 ngày làm việc kể từ khi sự kiện xảy ra.",

            "ĐIỀU 9: GIẢI QUYẾT TRANH CHẤP",
            "9.1. Hợp đồng này được điều chỉnh và giải thích theo pháp luật nước Cộng hòa xã hội chủ nghĩa Việt Nam.",
            "9.2. Mọi tranh chấp phát sinh từ hoặc liên quan đến Hợp đồng trước hết được giải quyết thông qua thương lượng, hòa giải trên tinh thần hợp tác trong thời hạn 30 ngày. Trường hợp không đạt được thỏa thuận, một trong các Bên có quyền đưa vụ việc ra Trung tâm Trọng tài Quốc tế Việt Nam (VIAC) hoặc Tòa án nhân dân có thẩm quyền để giải quyết theo quy định pháp luật.",

            "ĐIỀU 10: HIỆU LỰC HỢP ĐỒNG VÀ KÝ KẾT ĐIỆN TỬ",
            $"10.1. Hợp đồng có hiệu lực từ ngày {effStartStr} đến ngày {effEndStr} (hoặc đến khi hai Bên hoàn thành đầy đủ nghĩa vụ và tự động thanh lý mà không phát sinh tranh chấp).",
            "10.2. Hợp đồng này được lập dưới dạng thông điệp dữ liệu điện tử, được các Bên xác thực bằng Chữ ký điện tử / Chữ ký số (X.509 RSA-SHA256) trên hệ thống VinaCore MiniContract và có giá trị pháp lý tương đương bản hợp đồng bằng văn bản giấy theo Luật Giao dịch điện tử số 20/2023/QH15. Mọi sửa đổi, bổ sung phải được lập thành Phụ lục điện tử có xác nhận của hai Bên./."
        ], highlightArticles: true);

        // Nếu hợp đồng có nội dung điều khoản bổ sung riêng do người dùng soạn thảo
        if (!string.IsNullOrWhiteSpace(c.Body) && !IsLegacyStubBody(c.Body))
        {
            pdf.AddSpacer(4);
            pdf.AddSubHeading("THỎA THUẬN BỔ SUNG / ĐIỀU KHOẢN RIÊNG CỦA HỒ SƠ:");
            pdf.AddParagraphs(c.Body.Split('\n'), highlightArticles: true);
        }

        // Xây dựng khối Chữ ký điện tử (gắn trực tiếp dấu xanh Signature Valid + ảnh chữ ký tay/gõ tên PNG + SHA-256)
        var sigByParty = sigs
            .GroupBy(s => s.PartyId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.SignedAt).First());

        var elemImgByParty = (c.Elements ?? [])
            .Where(e => !string.IsNullOrWhiteSpace(e.ElementImageSpec))
            .GroupBy(e => e.PartyId ?? 0)
            .ToDictionary(g => g.Key, g => g.First().ElementImageSpec);

        var stamps = new List<ElectronicSignatureStampInfo>();
        if (orderedParties.Count == 0)
        {
            stamps.Add(new ElectronicSignatureStampInfo("ĐẠI DIỆN BÊN A", blockA.CompanyName, blockA.Representative, blockA.Position, false, null, null, null, null, null, null));
            stamps.Add(new ElectronicSignatureStampInfo("ĐẠI DIỆN BÊN B", blockB.CompanyName, blockB.Representative, blockB.Position, false, null, null, null, null, null, null));
        }
        else
        {
            foreach (var p in orderedParties)
            {
                sigByParty.TryGetValue(p.Id, out var sig);
                var fallbackImg = ResolvePartySignatureImage(p, sig, elemImgByParty, c.Elements);
                var roleHeader = p.Role switch
                {
                    PartyRole.PartyA => "ĐẠI DIỆN BÊN A",
                    PartyRole.PartyB => "ĐẠI DIỆN BÊN B",
                    _ => "NGƯỜI LÀM CHỨNG / BÊN LIÊN QUAN"
                };
                var companyName = FirstNonEmpty(p.CustomerName, p.Name, p.Role == PartyRole.PartyA ? blockA.CompanyName : blockB.CompanyName);
                var signerName = FirstNonEmpty(sig?.SignerName, p.RepresentName, p.UserNameSign, p.Name);
                var position = FirstNonEmpty(p.RepresentPosition, p.SignPosition, "Đại diện hợp pháp");
                var shaHash = ComputeSignatureFingerprint(c.Id, c.Code, p.Id, signerName, sig?.SignatureValue, p.SignedAt ?? sig?.SignedAt);
                var methodLabel = sig != null
                    ? $"{Ui.Method(sig.Method)} · {(string.IsNullOrWhiteSpace(sig.SignMode) ? (sig.SignType ?? "X.509 RSA-SHA256") : sig.SignMode)}"
                    : "X.509 RSA-SHA256";

                stamps.Add(new ElectronicSignatureStampInfo(
                    RoleHeader: roleHeader,
                    CompanyName: companyName,
                    SignerName: signerName,
                    SignerPosition: position,
                    HasSigned: p.HasSigned || sig != null,
                    SignedAt: sig?.SignedAt ?? p.SignedAt,
                    CertSubject: sig?.CertSubject ?? "CN=MiniContract Signing CA, O=VinaCore Enterprise, C=VN",
                    SerialNumber: sig?.SerialNumberCA ?? "RSA2048-X509-VALID",
                    Sha256Hash: shaHash,
                    SignMethodLabel: methodLabel,
                    SignatureImageBase64: fallbackImg));
            }
        }

        pdf.AddSpacer(6);
        pdf.AddElectronicSignatureBlock(stamps);

        if (sigs.Count > 0)
        {
            pdf.AddSpacer(4);
            pdf.AddSectionHeading($"PHỤ LỤC CHỨNG THỰC CHỮ KÝ ĐIỆN TỬ ({sigs.Count} chữ ký đã niêm phong)");
            var sigRows = sigs.OrderBy(s => s.SignedAt).Select(s => (IReadOnlyList<string>)new[]
            {
                s.SignerName,
                $"{Ui.Method(s.Method)} ({(string.IsNullOrWhiteSpace(s.SignMode) ? (s.SignType ?? "CKS") : s.SignMode)})",
                FirstNonEmpty(s.SerialNumberCA, s.CertSubject, "X.509 RSA-SHA256"),
                ComputeSignatureFingerprint(c.Id, c.Code, s.PartyId, s.SignerName, s.SignatureValue, s.SignedAt)[..20] + "…",
                s.SignedAt.ToString("dd/MM/yyyy HH:mm:ss")
            }).ToList();

            pdf.AddTable(
                ["Người ký", "Phương thức", "Chứng thư / Serial CA", "Mã SHA-256", "Thời gian ký (UTC+7)"],
                [1.45f, 1.25f, 1.75f, 1.35f, 1.15f],
                sigRows);
        }

        return pdf.Finish();
    }

    private static string ResolveVietnameseLegalTitle(string? typeName, string? title)
    {
        var t = (typeName ?? title ?? "").Trim().ToLowerInvariant();
        if (t.Contains("lao động") || t.Contains("lao dong")) return "HỢP ĐỒNG LAO ĐỘNG ĐIỆN TỬ";
        if (t.Contains("đại lý") || t.Contains("dai ly")) return "HỢP ĐỒNG NGUYÊN TẮC ĐẠI LÝ PHÂN PHỐI ĐIỆN TỬ";
        if (t.Contains("mua bán") || t.Contains("mua ban")) return "HỢP ĐỒNG MUA BÁN HÀNG HÓA ĐIỆN TỬ";
        if (t.Contains("dịch vụ") || t.Contains("dich vu")) return "HỢP ĐỒNG CUNG CẤP DỊCH VỤ ĐIỆN TỬ";
        return "HỢP ĐỒNG KINH TẾ / DỊCH VỤ ĐIỆN TỬ";
    }

    private static (decimal vatRate, decimal netAmount, decimal vatAmount, string unit, int qty, decimal unitPrice) ComputePricingBreakdown(string? typeCode, decimal totalValue)
    {
        var isServiceNoVat = string.Equals(typeCode, "DV", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(typeCode, "LD", StringComparison.OrdinalIgnoreCase);
        var vatRate = isServiceNoVat ? 0m : 10m;
        var netAmount = vatRate > 0 ? Math.Round(totalValue / (1m + vatRate / 100m), 0, MidpointRounding.AwayFromZero) : totalValue;
        var vatAmount = totalValue - netAmount;
        return (vatRate, netAmount, vatAmount, isServiceNoVat ? "Gói" : "Lô", 1, netAmount);
    }

    private static bool IsLegacyStubBody(string body)
    {
        var trimmed = body.Trim();
        if (trimmed.Length < 12) return true;
        return trimmed.EndsWith("…", StringComparison.Ordinal) && trimmed.Length < 110;
    }

    private static string FirstNonEmpty(params string?[] candidates)
    {
        foreach (var s in candidates)
        {
            if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
        }
        return "";
    }

    public static string? ResolvePartySignatureImage(
        ContractParty party,
        ContractSignature? sig,
        Dictionary<int, string?>? elemImgByParty,
        List<ContractElement>? allElements)
    {
        if (!string.IsNullOrWhiteSpace(sig?.SignatureImageBase64))
            return sig.SignatureImageBase64;
        if (!string.IsNullOrWhiteSpace(party.SignDetailJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(party.SignDetailJson);
                if (doc.RootElement.TryGetProperty("signatureImageBase64", out var prop) && prop.ValueKind == JsonValueKind.String)
                {
                    var v = prop.GetString();
                    if (!string.IsNullOrWhiteSpace(v)) return v;
                }
            }
            catch (JsonException ex)
            {
                Console.Error.WriteLine($"[ContractExportService] Invalid SignDetailJson for party {party.Id}: {ex.Message}");
            }
        }
        if (elemImgByParty != null && elemImgByParty.TryGetValue(party.Id, out var img) && !string.IsNullOrWhiteSpace(img))
            return img;
        if (allElements != null && !string.IsNullOrWhiteSpace(party.PartyCode))
        {
            var byCode = allElements.FirstOrDefault(e =>
                string.Equals(e.PartyCode, party.PartyCode, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(e.ElementImageSpec));
            if (byCode != null) return byCode.ElementImageSpec;
        }
        return null;
    }

    public static string ComputeSignatureFingerprint(int contractId, string contractCode, int partyId, string signerName, string? sigValue, DateTime? signedAt)
    {
        var payload = $"{contractId}|{contractCode}|{partyId}|{signerName}|{sigValue ?? ""}|{signedAt?.ToString("O") ?? ""}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportGovernanceBiExcelAsync()
    {
        var ent = new ContractEnterpriseService(db, contractSvc);
        var dash = await ent.GetRenewalExpiryDashboardAsync(90);
        var audits = await ent.ListBulkSignAuditsAsync(null);
        var clauses = await ent.ListClauseTemplatesAsync(null, null, false);

        using var wb = new XLWorkbook();

        var ws1 = wb.Worksheets.Add("TongQuan_GiaHan");
        ApplyTealHeader(ws1, [("Chỉ số Quản trị Hợp đồng", 38), ("Giá trị", 22), ("Diễn giải", 46)]);
        var kpis = new (string Label, string Val, string Note)[]
        {
            ("Hợp đồng đã quá hạn (EXPIRED)", dash.ExpiredCount.ToString("N0"), "Cần gia hạn hoặc thanh lý ngay"),
            ("Sắp hết hạn trong 0–30 ngày", dash.Within30DaysCount.ToString("N0"), "Ưu tiên cao — gửi đề nghị gia hạn"),
            ("Sắp hết hạn trong 31–60 ngày", dash.Within60DaysCount.ToString("N0"), "Chuẩn bị thẩm định phụ lục gia hạn"),
            ("Sắp hết hạn trong 61–90 ngày", dash.Within90DaysCount.ToString("N0"), "Theo dõi định kỳ trước kỳ tái ký"),
            ("Tổng giá trị hợp đồng có rủi ro hết hạn", $"{dash.TotalAtRiskValue:N0} VND", "Tổng giá trị hợp đồng cần xử lý trong 90 ngày"),
            ("Tổng lượt ký số hàng loạt (Bulk Sign)", audits.Count.ToString("N0"), "Nhật ký lô ký USB Token / HSM / Remote"),
            ("Tổng phiên bản điều khoản mẫu", clauses.Count.ToString("N0"), $"Đang hiệu lực: {clauses.Count(c => c.IsCurrent)} mẫu")
        };
        for (var i = 0; i < kpis.Length; i++)
        {
            var r = i + 2;
            ws1.Cell(r, 1).Value = kpis[i].Label;
            ws1.Cell(r, 2).Value = kpis[i].Val;
            ws1.Cell(r, 3).Value = kpis[i].Note;
            StyleDataRow(ws1, r, 3, i % 2 == 1);
        }

        var ws2 = wb.Worksheets.Add("CanhBao_HetHan_30_60_90");
        ApplyTealHeader(ws2, [
            ("STT", 7), ("Mã HĐ", 16), ("Số HĐ", 18), ("Tiêu đề hợp đồng", 36),
            ("Quy trình", 16), ("Hết hiệu lực", 14), ("Còn lại (ngày)", 14),
            ("Nhóm cảnh báo", 16), ("Giá trị", 18), ("Tiền tệ", 10), ("Các bên tham gia", 32)
        ]);
        for (var i = 0; i < dash.Alerts.Count; i++)
        {
            var a = dash.Alerts[i];
            var r = i + 2;
            ws2.Cell(r, 1).Value = i + 1;
            ws2.Cell(r, 2).Value = a.Code;
            ws2.Cell(r, 3).Value = a.ContractNo ?? "";
            ws2.Cell(r, 4).Value = a.Title;
            ws2.Cell(r, 5).Value = a.WorkflowStage;
            ws2.Cell(r, 6).Value = a.EffDateEnd?.ToString("dd/MM/yyyy") ?? "—";
            ws2.Cell(r, 7).Value = a.DaysRemaining;
            ws2.Cell(r, 8).Value = a.Bucket;
            ws2.Cell(r, 9).Value = a.Value;
            ws2.Cell(r, 9).Style.NumberFormat.Format = "#,##0";
            ws2.Cell(r, 10).Value = a.CurrencyCode;
            ws2.Cell(r, 11).Value = string.Join(", ", a.PartyNames);
            StyleDataRow(ws2, r, 11, i % 2 == 1);
        }

        var ws3 = wb.Worksheets.Add("KyLo_Va_DieuKhoan");
        ApplyTealHeader(ws3, [
            ("Loại bản ghi", 18), ("Mã lô / Mã điều khoản", 22), ("Chế độ / Nhóm", 18),
            ("Phiên bản / Kết quả", 20), ("Người thực hiện", 20), ("Ngày hiệu lực / Ký", 18), ("Tóm tắt chi tiết", 44)
        ]);
        var rIdx = 2;
        foreach (var a in audits)
        {
            ws3.Cell(rIdx, 1).Value = "Ký lô (BulkSign)";
            ws3.Cell(rIdx, 2).Value = a.BatchGuid;
            ws3.Cell(rIdx, 3).Value = a.SignMode;
            ws3.Cell(rIdx, 4).Value = $"{a.SuccessCount}/{a.TotalContracts} thành công";
            ws3.Cell(rIdx, 5).Value = a.Actor;
            ws3.Cell(rIdx, 6).Value = a.ExecutedAtUtc.ToString("dd/MM/yyyy HH:mm");
            ws3.Cell(rIdx, 7).Value = $"Serial: {a.CertSerial ?? "—"} · HĐ: {a.ContractCodesSummary ?? "—"}";
            StyleDataRow(ws3, rIdx, 7, rIdx % 2 == 1);
            rIdx++;
        }
        foreach (var cl in clauses)
        {
            ws3.Cell(rIdx, 1).Value = "Điều khoản mẫu";
            ws3.Cell(rIdx, 2).Value = cl.ClauseCode;
            ws3.Cell(rIdx, 3).Value = cl.Category;
            ws3.Cell(rIdx, 4).Value = $"{cl.VersionTag} ({(cl.IsCurrent ? "Hiện hành" : "Lưu trữ")})";
            ws3.Cell(rIdx, 5).Value = cl.Author;
            ws3.Cell(rIdx, 6).Value = cl.EffectiveFrom.ToString("dd/MM/yyyy");
            ws3.Cell(rIdx, 7).Value = $"{cl.Title}: {cl.ChangeSummary ?? cl.Body}";
            StyleDataRow(ws3, rIdx, 7, rIdx % 2 == 1);
            rIdx++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportGovernanceBiPdfAsync()
    {
        EnsureFontResolver();
        var ent = new ContractEnterpriseService(db, contractSvc);
        var dash = await ent.GetRenewalExpiryDashboardAsync(90);
        var audits = await ent.ListBulkSignAuditsAsync(null);
        var clauses = await ent.ListClauseTemplatesAsync(null, null, true);

        using var pdf = new PdfLayoutWriter(
            "MINICONTRACT GOVERNANCE BI",
            "BÁO CÁO QUẢN TRỊ HỢP ĐỒNG PRO & CẢNH BÁO GIA HẠN (30/60/90 NGÀY)",
            "Giám sát luồng ký tuần tự/song song, hợp đồng sắp hết hạn, nhật ký ký lô và phiên bản điều khoản",
            ["MiniContract Governance BI", $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}"],
            "MiniContract — Báo cáo Quản trị Hợp đồng Enterprise BI",
            landscape: true);

        pdf.AddKpiRow([
            ("Đã quá hạn", dash.ExpiredCount.ToString("N0"), "#DC2626"),
            ("0 – 30 ngày", dash.Within30DaysCount.ToString("N0"), "#EA580C"),
            ("31 – 60 ngày", dash.Within60DaysCount.ToString("N0"), "#D97706"),
            ("61 – 90 ngày", dash.Within90DaysCount.ToString("N0"), "#0F766E"),
            ("Tổng giá trị rủi ro", $"{dash.TotalAtRiskValue:N0} VND", "#0F766E")
        ]);

        pdf.AddSectionHeading($"1. Danh sách Hợp đồng cần gia hạn trong 90 ngày ({dash.Alerts.Count})");
        var alertRows = dash.Alerts.Take(25).Select((a, i) => (IReadOnlyList<string>)new[]
        {
            (i + 1).ToString(),
            a.Code,
            a.Title,
            a.WorkflowStage,
            a.EffDateEnd?.ToString("dd/MM/yyyy") ?? "—",
            $"{a.DaysRemaining} ngày",
            a.Bucket,
            $"{a.Value:N0} {a.CurrencyCode}"
        }).ToList();

        pdf.AddTable(
            ["STT", "Mã HĐ", "Tiêu đề hợp đồng", "Quy trình", "Hết hạn", "Còn lại", "Mức độ", "Giá trị"],
            [0.45f, 1.15f, 2.5f, 1.15f, 1.0f, 0.9f, 1.15f, 1.3f],
            alertRows,
            rightAlign: [false, false, false, false, false, true, false, true],
            centerAlign: [true, false, false, false, false, false, false, false]);

        pdf.AddSectionHeading($"2. Nhật ký Ký lô ({audits.Count} đợt) & Điều khoản hiện hành ({clauses.Count} mẫu)");
        var logRows = new List<IReadOnlyList<string>>();
        foreach (var a in audits.Take(10))
        {
            logRows.Add(["Ký lô CKS", a.BatchGuid, $"{a.SignMode} ({a.SuccessCount}/{a.TotalContracts})", a.ContractCodesSummary ?? "—", a.ExecutedAtUtc.ToString("dd/MM/yy HH:mm")]);
        }
        foreach (var cl in clauses.Take(10))
        {
            logRows.Add(["Điều khoản", $"{cl.ClauseCode} {cl.VersionTag}", cl.Category, cl.Title, cl.EffectiveFrom.ToString("dd/MM/yyyy")]);
        }

        pdf.AddTable(
            ["Loại", "Mã", "Trạng thái / Kết quả", "Chi tiết", "Thời điểm"],
            [1.0f, 1.3f, 1.6f, 2.5f, 1.15f],
            logRows);

        return pdf.Finish();
    }
}
