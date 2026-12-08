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

    private static object? LookupCI(Dictionary<string, object?> row, string key)
    {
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
            .OrderBy(s => s.SignedAt)
            .ToListAsync();

        var (statusText, _) = Ui.Status(c.Status);
        var (effText, _) = Ui.Eff(c.EffStatus);
        var stage = string.IsNullOrWhiteSpace(c.WorkflowStage) ? statusText : c.WorkflowStage;
        var signMode = string.IsNullOrWhiteSpace(c.SigningMode) ? (c.FlagCheckOrderSign ? "SEQUENTIAL" : "PARALLEL") : c.SigningMode;

        using var pdf = new PdfLayoutWriter(
            "MINICONTRACT — QCONTRACT PRO",
            "HỒ SƠ HỢP ĐỒNG ĐIỆN TỬ",
            $"{c.Code} · Số HĐ: {c.DisplayNo}",
            ["MiniContract — QContract Pro", $"In lúc: {DateTime.Now:dd/MM/yyyy HH:mm}"],
            $"MiniContract · Mã hồ sơ {c.Code}",
            landscape: false);

        pdf.AddSectionHeading(c.Title);
        pdf.AddInfoBox([
            $"Loại hợp đồng: {c.Type?.Name ?? "Tiêu chuẩn"}  |  Giá trị: {c.Value:N0} {c.CurrencyCode}  |  Trạng thái: {statusText} ({effText})",
            $"Quy trình Pro: {stage}  |  Luồng ký: {signMode}  |  Phê duyệt pháp chế: {(string.IsNullOrWhiteSpace(c.LegalReviewedBy) ? "Chờ thẩm định" : c.LegalReviewedBy)}",
            $"Hiệu lực: {(c.EffDateStart.HasValue ? c.EffDateStart.Value.ToString("dd/MM/yyyy") : "—")} -> {(c.EffDateEnd.HasValue ? c.EffDateEnd.Value.ToString("dd/MM/yyyy") : "Không xác định")}"
        ]);

        pdf.AddSectionHeading("1. Các bên tham gia & Tiến độ ký");
        var orderedParties = c.Parties.OrderBy(p => p.SignOrder).ThenBy(p => p.Id).ToList();
        var partyRows = orderedParties.Select(p => (IReadOnlyList<string>)new[]
        {
            p.SignOrder.ToString(),
            Ui.Role(p.Role),
            string.IsNullOrWhiteSpace(p.CustomerName) ? p.Name : $"{p.Name} ({p.CustomerName})",
            $"{p.Email ?? "—"} · MST: {p.TaxCode ?? "—"}",
            p.HasSigned ? $"Đã ký ({p.SignedAt:dd/MM/yy HH:mm})" : "Chờ ký"
        }).ToList();

        pdf.AddTable(
            ["TT", "Vai trò", "Đơn vị / Đại diện", "Liên hệ / MST", "Trạng thái"],
            [0.45f, 1.0f, 2.2f, 2.0f, 1.3f],
            partyRows,
            centerAlign: [true, false, false, false, false]);

        pdf.AddSectionHeading("2. Nội dung điều khoản hợp đồng");
        var bodyLines = string.IsNullOrWhiteSpace(c.Body)
            ? new[] { "(Không có nội dung văn bản đính kèm)" }
            : c.Body.Split('\n');
        pdf.AddParagraphs(bodyLines, highlightArticles: true);

        if (sigs.Count > 0)
        {
            pdf.AddSpacer(6);
            pdf.AddSectionHeading($"3. Chứng thực chữ ký điện tử ({sigs.Count})");
            var sigRows = sigs.Select(s => (IReadOnlyList<string>)new[]
            {
                s.SignerName,
                Ui.Method(s.Method),
                s.SerialNumberCA ?? s.CertSubject ?? s.SignatureValue ?? "Verified",
                s.SignedAt.ToString("dd/MM/yyyy HH:mm")
            }).ToList();

            pdf.AddTable(
                ["Người ký", "Phương thức", "Chứng thư số / Hash", "Thời gian"],
                [1.5f, 1.15f, 2.1f, 1.15f],
                sigRows);
        }

        return pdf.Finish();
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
