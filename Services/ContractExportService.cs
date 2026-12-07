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
}
