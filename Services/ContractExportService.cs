using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniContract.Services;

/// <summary>
/// Hợp đồng dịch vụ xuất dữ liệu Hợp đồng điện tử ra Excel (.xlsx) và PDF (.pdf).
/// </summary>
public interface IContractExportService
{
    /// <summary>Xuất workbook Excel nhiều sheet: Hợp đồng, Bên ký &amp; Chữ ký, Nhật ký hệ thống.</summary>
    Task<byte[]> ExportContractsExcelAsync(ContractSearchFilter filter);

    /// <summary>Xuất báo cáo tổng hợp Hợp đồng điện tử ra PDF bằng QuestPDF.</summary>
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
/// Triển khai xuất Excel (ClosedXML) và PDF (QuestPDF) từ dữ liệu thật trong cơ sở dữ liệu.
/// </summary>
public sealed class ContractExportService(AppDbContext db, IContractService contractSvc) : IContractExportService
{
    private static readonly string PdfFont = OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial";
    private const string TealHeaderHex = "#0F766E";
    private const string ZebraRowHex = "#F8FAFC";
    private const string BorderHex = "#CBD5E1";

    static ContractExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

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
        QuestPDF.Settings.License = LicenseType.Community;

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

        var bytes = Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(t => t.FontFamily(PdfFont).FontSize(9).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("BÁO CÁO TỔNG HỢP HỢP ĐỒNG ĐIỆN TỬ")
                                .FontSize(16f).Bold().FontColor(TealHeaderHex);
                            left.Item().Text("Danh sách hợp đồng, tiến độ ký số các bên và tổng hợp giá trị hiệu lực")
                                .FontSize(9f).FontColor("#475569");
                        });
                        row.ConstantItem(210).AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text("MiniContract — Hợp đồng Điện tử").Bold().FontSize(9.5f).FontColor("#0F172A");
                            right.Item().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8.5f).FontColor("#64748B");
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(TealHeaderHex);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(10);

                    // Strip KPI tổng hợp
                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        AddKpiBox(row.RelativeItem(), "Tổng hợp đồng", totalCount.ToString("N0"), "#0F766E");
                        AddKpiBox(row.RelativeItem(), "Bản nháp", draftCount.ToString("N0"), "#64748B");
                        AddKpiBox(row.RelativeItem(), "Đang chờ ký", awaitingCount.ToString("N0"), "#D97706");
                        AddKpiBox(row.RelativeItem(), "Đã hoàn tất", completedCount.ToString("N0"), "#059669");
                        AddKpiBox(row.RelativeItem(), "Đã hủy", cancelledCount.ToString("N0"), "#DC2626");
                        AddKpiBox(row.RelativeItem(1.5f), "Tổng giá trị quy đổi (VND)", $"{totalValue:N0} ₫", "#0F766E");
                    });

                    // Bảng danh sách hợp đồng
                    col.Item().Text($"1. Danh sách Hợp đồng điện tử ({totalCount} hồ sơ)").Bold().FontSize(10.5f).FontColor("#0F172A");

                    if (contracts.Count == 0)
                    {
                        col.Item().Border(1).BorderColor(BorderHex).Background(ZebraRowHex).Padding(12)
                            .Text("Không có hợp đồng nào phù hợp với điều kiện lọc hiện tại.").FontColor("#64748B");
                    }
                    else
                    {
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(28);   // STT
                                c.ConstantColumn(78);   // Mã HĐ
                                c.ConstantColumn(82);   // Số HĐ
                                c.RelativeColumn(2.2f); // Tiêu đề
                                c.RelativeColumn(1.2f); // Loại HĐ
                                c.ConstantColumn(88);   // Giá trị
                                c.ConstantColumn(48);   // Ký
                                c.ConstantColumn(96);   // Trạng thái
                                c.ConstantColumn(68);   // Ngày lập
                            });

                            table.Header(h =>
                            {
                                string[] headers = ["STT", "Mã HĐ", "Số HĐ", "Tiêu đề hợp đồng", "Loại hợp đồng", "Giá trị", "Đã ký", "Trạng thái", "Ngày lập"];
                                foreach (var title in headers)
                                {
                                    h.Cell().Background(TealHeaderHex).PaddingVertical(5).PaddingHorizontal(4)
                                        .Text(title).Bold().FontSize(8.5f).FontColor(Colors.White);
                                }
                            });

                            for (var i = 0; i < contracts.Count; i++)
                            {
                                var c = contracts[i];
                                var bg = i % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                                var (statusText, _) = Ui.Status(c.Status);
                                var signedCount = Math.Max(c.SignedCount, sigCounts.GetValueOrDefault(c.Id, 0));
                                var partyTotal = c.Parties.Count;

                                AddPdfCell(table, (i + 1).ToString(), bg, alignRight: true);
                                AddPdfCell(table, c.Code, bg);
                                AddPdfCell(table, string.IsNullOrWhiteSpace(c.ContractNo) ? "—" : c.ContractNo, bg);
                                AddPdfCell(table, c.Title, bg);
                                AddPdfCell(table, c.Type?.Name ?? "—", bg);
                                AddPdfCell(table, $"{c.Value:N0} {c.CurrencyCode}", bg, alignRight: true);
                                AddPdfCell(table, $"{signedCount}/{partyTotal}", bg, alignCenter: true);
                                AddPdfCell(table, statusText, bg);
                                AddPdfCell(table, (c.ContractDate ?? c.CreatedAt).ToString("dd/MM/yyyy"), bg);
                            }
                        });
                    }

                    // Nhật ký chữ ký gần nhất
                    if (recentSigs.Count > 0)
                    {
                        col.Item().PaddingTop(4).Text($"2. Nhật ký chữ ký điện tử gần nhất ({recentSigs.Count} lượt ký)").Bold().FontSize(10.5f).FontColor("#0F172A");
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(28);
                                c.ConstantColumn(82);
                                c.RelativeColumn(1.5f);
                                c.RelativeColumn(1.2f);
                                c.ConstantColumn(95);
                                c.RelativeColumn(1.4f);
                                c.ConstantColumn(92);
                            });

                            table.Header(h =>
                            {
                                string[] headers = ["STT", "Mã HĐ", "Hợp đồng", "Người ký", "Phương thức", "Chứng thư / Serial", "Thời gian ký"];
                                foreach (var title in headers)
                                {
                                    h.Cell().Background(TealHeaderHex).PaddingVertical(5).PaddingHorizontal(4)
                                        .Text(title).Bold().FontSize(8.5f).FontColor(Colors.White);
                                }
                            });

                            for (var i = 0; i < recentSigs.Count; i++)
                            {
                                var s = recentSigs[i];
                                var bg = i % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                                contractMap.TryGetValue(s.ContractId, out var c);
                                AddPdfCell(table, (i + 1).ToString(), bg, alignRight: true);
                                AddPdfCell(table, c?.Code ?? $"#{s.ContractId}", bg);
                                AddPdfCell(table, c?.Title ?? "—", bg);
                                AddPdfCell(table, s.SignerName, bg);
                                AddPdfCell(table, $"{Ui.Method(s.Method)} ({Ui.SignTypeLabel(s.SignType)})", bg);
                                AddPdfCell(table, s.SerialNumberCA ?? s.CertSubject ?? "Đã xác thực", bg);
                                AddPdfCell(table, s.SignedAt.ToString("dd/MM/yyyy HH:mm"), bg);
                            }
                        });
                    }
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text("MiniContract — Báo cáo tổng hợp Hợp đồng Điện tử").FontSize(8).FontColor("#64748B");
                    row.ConstantItem(120).AlignRight().Text(t =>
                    {
                        t.DefaultTextStyle(s => s.FontSize(8).FontColor("#64748B"));
                        t.Span("Trang ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            });
        }).GeneratePdf();

        return bytes;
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

    private static void ApplyTealHeader(IXLWorksheet ws, (string Title, double Width)[] headers)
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

    private static void StyleDataRow(IXLWorksheet ws, int row, int colCount, bool zebra)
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

    private static void AddKpiBox(IContainer container, string label, string value, string accentHex)
    {
        container.Border(1).BorderColor(BorderHex).Background("#F8FAFC").Padding(8).Column(c =>
        {
            c.Item().Text(label).FontSize(8).FontColor("#475569");
            c.Item().PaddingTop(2).Text(value).FontSize(12).Bold().FontColor(accentHex);
        });
    }

    private static void AddPdfCell(TableDescriptor table, string text, string bgHex, bool alignRight = false, bool alignCenter = false)
    {
        var cell = table.Cell().Background(bgHex).BorderBottom(0.5f).BorderColor("#E2E8F0")
            .PaddingVertical(4).PaddingHorizontal(4);

        if (alignRight) cell.AlignRight().Text(text).FontSize(8.5f);
        else if (alignCenter) cell.AlignCenter().Text(text).FontSize(8.5f);
        else cell.Text(text).FontSize(8.5f);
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
        QuestPDF.Settings.License = LicenseType.Community;
        var (cols, rows) = NormalizeTable(req);
        var title = string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO DỮ LIỆU DANH MỤC" : req.Title!.Trim();
        var subtitle = string.IsNullOrWhiteSpace(req.Subtitle) ? $"Tổng số bản ghi: {rows.Count}" : req.Subtitle!.Trim();
        var visibleCols = cols.Take(10).ToList();

        var bytes = Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(t => t.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text(title.ToUpperInvariant()).FontSize(14f).Bold().FontColor(TealHeaderHex);
                            left.Item().Text(subtitle).FontSize(9f).FontColor("#475569");
                        });
                        row.ConstantItem(210).AlignRight().Column(right =>
                        {
                            right.Item().AlignRight().Text("MiniContract — QContract eSign Pro").Bold().FontSize(9f).FontColor("#0F172A");
                            right.Item().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8f).FontColor("#64748B");
                        });
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1.5f).LineColor(TealHeaderHex);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);
                            foreach (var _ in visibleCols) c.RelativeColumn();
                        });

                        table.Header(h =>
                        {
                            h.Cell().Background(TealHeaderHex).Padding(5).AlignCenter().Text("STT").Bold().FontColor("#FFFFFF").FontSize(8f);
                            foreach (var vc in visibleCols)
                            {
                                var lbl = string.IsNullOrWhiteSpace(vc.Label) ? vc.Key : vc.Label!;
                                h.Cell().Background(TealHeaderHex).Padding(5).Text(lbl).Bold().FontColor("#FFFFFF").FontSize(8f);
                            }
                        });

                        if (rows.Count == 0)
                        {
                            table.Cell().ColumnSpan((uint)(visibleCols.Count + 1)).Padding(12).AlignCenter()
                                .Text("Chưa có dữ liệu phù hợp bộ lọc.").FontColor("#64748B");
                        }
                        else
                        {
                            for (var i = 0; i < rows.Count; i++)
                            {
                                var bg = i % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                                AddPdfCell(table, (i + 1).ToString(), bg, alignCenter: true);
                                foreach (var vc in visibleCols)
                                {
                                    var text = FormatTableCell(LookupCI(rows[i], vc.Key));
                                    AddPdfCell(table, string.IsNullOrEmpty(text) ? "—" : text, bg);
                                }
                            }
                        }
                    });
                });

                page.Footer().Row(f =>
                {
                    f.RelativeItem().Text($"MiniContract · Tổng bản ghi: {rows.Count}").FontSize(8f).FontColor("#64748B");
                    f.ConstantItem(120).AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(8f).FontColor("#64748B");
                        x.CurrentPageNumber().FontSize(8f).FontColor("#64748B");
                        x.Span(" / ").FontSize(8f).FontColor("#64748B");
                        x.TotalPages().FontSize(8f).FontColor("#64748B");
                    });
                });
            });
        }).GeneratePdf();

        return bytes;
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
        QuestPDF.Settings.License = LicenseType.Community;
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

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(t => t.FontFamily(PdfFont).FontSize(9.5f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(l =>
                        {
                            l.Item().Text("HỒ SƠ HỢP ĐỒNG ĐIỆN TỬ").FontSize(15f).Bold().FontColor(TealHeaderHex);
                            l.Item().Text($"{c.Code} · Số HĐ: {c.DisplayNo}").FontSize(9.5f).FontColor("#475569");
                        });
                        row.ConstantItem(180).AlignRight().Column(r =>
                        {
                            r.Item().AlignRight().Text("MiniContract — QContract Pro").Bold().FontSize(9f);
                            r.Item().AlignRight().Text($"In lúc: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8f).FontColor("#64748B");
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(TealHeaderHex);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Text(c.Title).FontSize(13f).Bold().FontColor("#0F172A");

                    col.Item().Border(1).BorderColor(BorderHex).Background(ZebraRowHex).Padding(10).Column(info =>
                    {
                        info.Spacing(4);
                        info.Item().Text($"Loại hợp đồng: {c.Type?.Name ?? "Tiêu chuẩn"}  |  Giá trị: {c.Value:N0} {c.CurrencyCode}  |  Trạng thái: {statusText} ({effText})");
                        info.Item().Text($"Quy trình Pro: {stage}  |  Luồng ký: {signMode}  |  Phê duyệt pháp chế: {(string.IsNullOrWhiteSpace(c.LegalReviewedBy) ? "Chờ thẩm định" : c.LegalReviewedBy)}");
                        info.Item().Text($"Hiệu lực: {(c.EffDateStart.HasValue ? c.EffDateStart.Value.ToString("dd/MM/yyyy") : "—")} -> {(c.EffDateEnd.HasValue ? c.EffDateEnd.Value.ToString("dd/MM/yyyy") : "Không xác định")}");
                    });

                    col.Item().Text("1. Các bên tham gia & Tiến độ ký").Bold().FontSize(10.5f).FontColor(TealHeaderHex);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(30);
                            cols.ConstantColumn(75);
                            cols.RelativeColumn(1.8f);
                            cols.RelativeColumn(1.5f);
                            cols.ConstantColumn(85);
                        });
                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "TT", "Vai trò", "Đơn vị / Đại diện", "Liên hệ / MST", "Trạng thái" })
                                h.Cell().Background(TealHeaderHex).Padding(5).Text(hdr).Bold().FontSize(8.5f).FontColor(Colors.White);
                        });

                        var orderedParties = c.Parties.OrderBy(p => p.SignOrder).ThenBy(p => p.Id).ToList();
                        for (var i = 0; i < orderedParties.Count; i++)
                        {
                            var p = orderedParties[i];
                            var bg = i % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                            AddPdfCell(table, p.SignOrder.ToString(), bg, alignCenter: true);
                            AddPdfCell(table, Ui.Role(p.Role), bg);
                            AddPdfCell(table, string.IsNullOrWhiteSpace(p.CustomerName) ? p.Name : $"{p.Name} ({p.CustomerName})", bg);
                            AddPdfCell(table, $"{p.Email ?? "—"} · MST: {p.TaxCode ?? "—"}", bg);
                            AddPdfCell(table, p.HasSigned ? $"Đã ký ({p.SignedAt:dd/MM/yy HH:mm})" : "Chờ ký", bg);
                        }
                    });

                    col.Item().Text("2. Nội dung điều khoản hợp đồng").Bold().FontSize(10.5f).FontColor(TealHeaderHex);
                    col.Item().Border(1).BorderColor(BorderHex).Padding(10).Text(string.IsNullOrWhiteSpace(c.Body) ? "(Không có nội dung văn bản đính kèm)" : c.Body).FontSize(9f).LineHeight(1.35f);

                    if (sigs.Count > 0)
                    {
                        col.Item().Text($"3. Chứng thực chữ ký điện tử ({sigs.Count})").Bold().FontSize(10.5f).FontColor(TealHeaderHex);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(1.3f);
                                cols.ConstantColumn(95);
                                cols.RelativeColumn(1.6f);
                                cols.ConstantColumn(90);
                            });
                            table.Header(h =>
                            {
                                foreach (var hdr in new[] { "Người ký", "Phương thức", "Chứng thư số / Hash", "Thời gian" })
                                    h.Cell().Background(TealHeaderHex).Padding(5).Text(hdr).Bold().FontSize(8.5f).FontColor(Colors.White);
                            });
                            for (var i = 0; i < sigs.Count; i++)
                            {
                                var s = sigs[i];
                                var bg = i % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                                AddPdfCell(table, s.SignerName, bg);
                                AddPdfCell(table, Ui.Method(s.Method), bg);
                                AddPdfCell(table, s.SerialNumberCA ?? s.CertSubject ?? s.SignatureValue ?? "Verified", bg);
                                AddPdfCell(table, s.SignedAt.ToString("dd/MM/yyyy HH:mm"), bg);
                            }
                        });
                    }
                });

                page.Footer().Row(f =>
                {
                    f.RelativeItem().Text($"MiniContract · Mã hồ sơ {c.Code}").FontSize(8f).FontColor("#64748B");
                    f.ConstantItem(100).AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(8f).FontColor("#64748B");
                        x.CurrentPageNumber().FontSize(8f).FontColor("#64748B");
                        x.Span("/").FontSize(8f).FontColor("#64748B");
                        x.TotalPages().FontSize(8f).FontColor("#64748B");
                    });
                });
            });
        }).GeneratePdf();
    }

    /// <inheritdoc />
    public async Task<byte[]> ExportGovernanceBiExcelAsync()
    {
        var ent = new ContractEnterpriseService(db, contractSvc);
        var dash = await ent.GetRenewalExpiryDashboardAsync(90);
        var audits = await ent.ListBulkSignAuditsAsync(null);
        var clauses = await ent.ListClauseTemplatesAsync(null, null, false);

        using var wb = new XLWorkbook();

        // Sheet 1: TongQuan_GiaHan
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

        // Sheet 2: CanhBao_HetHan_30_60_90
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

        // Sheet 3: NhatKy_KyLo_Va_DieuKhoan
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
        QuestPDF.Settings.License = LicenseType.Community;
        var ent = new ContractEnterpriseService(db, contractSvc);
        var dash = await ent.GetRenewalExpiryDashboardAsync(90);
        var audits = await ent.ListBulkSignAuditsAsync(null);
        var clauses = await ent.ListClauseTemplatesAsync(null, null, true);

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(t => t.FontFamily(PdfFont).FontSize(8.5f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(l =>
                        {
                            l.Item().Text("BÁO CÁO QUẢN TRỊ HỢP ĐỒNG PRO & CẢNH BÁO GIA HẠN (30/60/90 NGÀY)")
                                .FontSize(14f).Bold().FontColor(TealHeaderHex);
                            l.Item().Text("Giám sát luồng ký tuần tự/song song, hợp đồng sắp hết hạn, nhật ký ký lô và phiên bản điều khoản")
                                .FontSize(8.5f).FontColor("#475569");
                        });
                        row.ConstantItem(200).AlignRight().Column(r =>
                        {
                            r.Item().AlignRight().Text("MiniContract Governance BI").Bold().FontSize(9f);
                            r.Item().AlignRight().Text($"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8f).FontColor("#64748B");
                        });
                    });
                    col.Item().PaddingTop(5).LineHorizontal(1.5f).LineColor(TealHeaderHex);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        AddKpiBox(row.RelativeItem(), "Đã quá hạn", dash.ExpiredCount.ToString("N0"), "#DC2626");
                        AddKpiBox(row.RelativeItem(), "0 – 30 ngày", dash.Within30DaysCount.ToString("N0"), "#EA580C");
                        AddKpiBox(row.RelativeItem(), "31 – 60 ngày", dash.Within60DaysCount.ToString("N0"), "#D97706");
                        AddKpiBox(row.RelativeItem(), "61 – 90 ngày", dash.Within90DaysCount.ToString("N0"), "#0F766E");
                        AddKpiBox(row.RelativeItem(1.5f), "Tổng giá trị rủi ro", $"{dash.TotalAtRiskValue:N0} VND", "#0F766E");
                    });

                    col.Item().Text($"1. Danh sách Hợp đồng cần gia hạn trong 90 ngày ({dash.Alerts.Count})").Bold().FontSize(10f);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);
                            c.ConstantColumn(78);
                            c.RelativeColumn(2f);
                            c.ConstantColumn(80);
                            c.ConstantColumn(68);
                            c.ConstantColumn(55);
                            c.ConstantColumn(75);
                            c.ConstantColumn(86);
                        });
                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "STT", "Mã HĐ", "Tiêu đề hợp đồng", "Quy trình", "Hết hạn", "Còn lại", "Mức độ", "Giá trị" })
                                h.Cell().Background(TealHeaderHex).Padding(4).Text(hdr).Bold().FontSize(8f).FontColor(Colors.White);
                        });
                        for (var i = 0; i < Math.Min(dash.Alerts.Count, 25); i++)
                        {
                            var a = dash.Alerts[i];
                            var bg = i % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                            AddPdfCell(table, (i + 1).ToString(), bg, alignCenter: true);
                            AddPdfCell(table, a.Code, bg);
                            AddPdfCell(table, a.Title, bg);
                            AddPdfCell(table, a.WorkflowStage, bg);
                            AddPdfCell(table, a.EffDateEnd?.ToString("dd/MM/yyyy") ?? "—", bg);
                            AddPdfCell(table, $"{a.DaysRemaining} ngày", bg, alignRight: true);
                            AddPdfCell(table, a.Bucket, bg);
                            AddPdfCell(table, $"{a.Value:N0} {a.CurrencyCode}", bg, alignRight: true);
                        }
                    });

                    col.Item().Text($"2. Nhật ký Ký lô ({audits.Count} đợt) & Điều khoản hiện hành ({clauses.Count} mẫu)").Bold().FontSize(10f);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(88);
                            c.ConstantColumn(95);
                            c.RelativeColumn(1.4f);
                            c.RelativeColumn(1.8f);
                            c.ConstantColumn(92);
                        });
                        table.Header(h =>
                        {
                            foreach (var hdr in new[] { "Loại", "Mã", "Trạng thái / Kết quả", "Chi tiết", "Thời điểm" })
                                h.Cell().Background(TealHeaderHex).Padding(4).Text(hdr).Bold().FontSize(8f).FontColor(Colors.White);
                        });
                        var rowIdx = 0;
                        foreach (var a in audits.Take(10))
                        {
                            var bg = rowIdx++ % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                            AddPdfCell(table, "Ký lô CKS", bg);
                            AddPdfCell(table, a.BatchGuid, bg);
                            AddPdfCell(table, $"{a.SignMode} ({a.SuccessCount}/{a.TotalContracts})", bg);
                            AddPdfCell(table, a.ContractCodesSummary ?? "—", bg);
                            AddPdfCell(table, a.ExecutedAtUtc.ToString("dd/MM/yy HH:mm"), bg);
                        }
                        foreach (var cl in clauses.Take(10))
                        {
                            var bg = rowIdx++ % 2 == 1 ? ZebraRowHex : "#FFFFFF";
                            AddPdfCell(table, "Điều khoản", bg);
                            AddPdfCell(table, $"{cl.ClauseCode} {cl.VersionTag}", bg);
                            AddPdfCell(table, cl.Category, bg);
                            AddPdfCell(table, cl.Title, bg);
                            AddPdfCell(table, cl.EffectiveFrom.ToString("dd/MM/yyyy"), bg);
                        }
                    });
                });

                page.Footer().Row(f =>
                {
                    f.RelativeItem().Text("MiniContract — Báo cáo Quản trị Hợp đồng Enterprise BI").FontSize(8f).FontColor("#64748B");
                    f.ConstantItem(100).AlignRight().Text(x =>
                    {
                        x.Span("Trang ").FontSize(8f).FontColor("#64748B");
                        x.CurrentPageNumber().FontSize(8f).FontColor("#64748B");
                        x.Span("/").FontSize(8f).FontColor("#64748B");
                        x.TotalPages().FontSize(8f).FontColor("#64748B");
                    });
                });
            });
        }).GeneratePdf();
    }
}
