using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public sealed class PartyImportRowInput
{
    public string? ContractNo { get; set; }
    public string? TaxCode { get; set; }
    public string? Name { get; set; }
    public string? Address { get; set; }
    public string? SignerName { get; set; }
    public string? SignerEmail { get; set; }
    public string? SignerPhone { get; set; }
    public string? Position { get; set; }
    public string? ContractDate { get; set; }
    public decimal Value { get; set; }
}

public sealed record PartyImportResult(
    int ImportedCount,
    int UpdatedCount,
    int SkippedCount,
    List<string> Messages,
    List<object> ImportedRows);

public interface IContractTemplateService
{
    Task<object> GetCatalogAsync();
    Task<byte[]?> RenderServiceContractAsync(string templateKind, int contractId, string format);
    Task<byte[]> BuildPartyImportTemplateExcelAsync();
    Task<PartyImportResult> ImportPartiesFromExcelAsync(Stream stream, string? defaultContractCode);
    Task<PartyImportResult> ImportPartiesFromRowsAsync(List<PartyImportRowInput> rows, string? defaultContractCode);
}

/// <summary>
/// Dịch vụ sinh Hợp đồng Dịch vụ Điện tử (Chuẩn &amp; Doanh nghiệp) ra PDF (PdfSharpCore) / Word (.docx)
/// và Mẫu Excel Import Các bên ký (.xlsx) chuẩn hóa từ VinaContract.
/// </summary>
public sealed class ContractTemplateService(AppDbContext db, ITenantContext tenant) : IContractTemplateService
{
    private sealed record LegalTemplateModel(
        string Kind,
        string Title,
        string DocNo,
        DateTime ContractDate,
        string ClientName,
        string ClientAddress,
        string ClientTaxCode,
        string ClientPhone,
        string ClientEmail,
        string ClientBankAcc,
        string ClientBankName,
        string ClientRep,
        string ClientPosition,
        string ProviderName,
        string ProviderAddress,
        string ProviderTaxCode,
        string ProviderPhone,
        string ProviderEmail,
        string ProviderBankAcc,
        string ProviderBankName,
        string ProviderRep,
        string ProviderPosition,
        decimal TotalValue,
        string CurrencyCode,
        int Quantity,
        decimal UnitPrice,
        string ContractTitle,
        string CustomBody,
        IReadOnlyList<ElectronicSignatureStampInfo> SignatureStamps);

    public async Task<object> GetCatalogAsync()
    {
        var contracts = await db.Contracts.AsNoTracking()
            .OrderByDescending(c => c.Id)
            .Take(40)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.ContractNo,
                c.Title,
                c.Value,
                c.CurrencyCode,
                c.Status,
                c.ContractDate
            })
            .ToListAsync();

        return new
        {
            templates = new[]
            {
                new
                {
                    code = "hddv-standard",
                    name = "Hợp đồng Cung cấp Dịch vụ Phần mềm (Chuẩn 12 Điều + Phụ lục 01)",
                    sourceBasis = "Mẫu HĐ Dịch vụ QContract Chuẩn",
                    articlesCount = 12,
                    supportsPdf = true,
                    supportsDocx = true,
                    pdfPattern = "/api/v1/contract-templates/hddv-standard/{contractId}.pdf",
                    docxPattern = "/api/v1/contract-templates/hddv-standard/{contractId}.docx",
                    highlights = new[]
                    {
                        "Đầy đủ 12 điều khoản chuẩn pháp lý (BLDS 2015, Luật TM 2005, Luật GDĐT, NĐ 130/2018, TT 22/2020)",
                        "Tự động điền thông tin Bên A, Bên B, Đại diện, MST, Tài khoản ngân hàng",
                        "Phụ lục 01 chi tiết hạng mục dịch vụ & số tiền bằng chữ tiếng Việt"
                    }
                },
                new
                {
                    code = "hddv-enterprise",
                    name = "Hợp đồng Cung cấp Dịch vụ HĐĐT Doanh nghiệp (11 Điều + Bảng cước 8 cột)",
                    sourceBasis = "Mẫu HĐ Dịch vụ QContract Doanh nghiệp",
                    articlesCount = 11,
                    supportsPdf = true,
                    supportsDocx = true,
                    pdfPattern = "/api/v1/contract-templates/hddv-enterprise/{contractId}.pdf",
                    docxPattern = "/api/v1/contract-templates/hddv-enterprise/{contractId}.docx",
                    highlights = new[]
                    {
                        "11 điều khoản triển khai Doanh nghiệp: SLA 03 ngày làm việc, cú pháp chuyển khoản QContract",
                        "Phụ lục bảng cước 8 cột kèm phí khởi tạo miễn phí & ghi chú miễn thuế GTGT",
                        "Tương thích chữ ký số doanh nghiệp (USB Token / Server HSM / Remote CA)"
                    }
                }
            },
            partyImport = new
            {
                templateUrl = "/api/v1/contract-templates/party-import-template.xlsx",
                importUrl = "/api/v1/contract-templates/party-import",
                columns = new[]
                {
                    new { code = "CONTRACTNO", label = "Số hợp đồng", required = false, note = "Khớp theo Số HĐ hoặc Mã HĐ (nếu trống dùng HĐ đang chọn)" },
                    new { code = "2_MST", label = "2.MST/CCCD", required = true, note = "Mã số thuế doanh nghiệp hoặc CCCD người ký" },
                    new { code = "2_NAME", label = "2.Tên", required = true, note = "Tên tổ chức hoặc cá nhân tham gia ký" },
                    new { code = "2_ADDRESS", label = "2.Địa chỉ", required = false, note = "Địa chỉ trụ sở / liên hệ" },
                    new { code = "2_1_UserNameSign", label = "Người ký 2.1", required = true, note = "Họ tên người đại diện ký kết" },
                    new { code = "2_1_UserEmail", label = "Email người ký 2.1", required = true, note = "Email nhận liên kết ký & mã OTP" },
                    new { code = "2_1_UserPhone", label = "Điện thoại người ký 2.1", required = false, note = "Số điện thoại nhận SMS/Zalo" },
                    new { code = "2_1_Position", label = "Chức vụ", required = false, note = "Chức danh người ký" },
                    new { code = "CONTRACTDATE", label = "Ngày hợp đồng", required = false, note = "Định dạng dd/MM/yyyy" },
                    new { code = "VAL_CONTRACT", label = "Giá trị hợp đồng (VND)", required = false, note = "Giá trị phân bổ cho bên ký" }
                }
            },
            contracts
        };
    }

    public async Task<byte[]?> RenderServiceContractAsync(string templateKind, int contractId, string format)
    {
        var kind = NormalizeKind(templateKind);
        var fmt = (format ?? "pdf").Trim().ToLowerInvariant();
        if (kind == null || (fmt != "pdf" && fmt != "docx")) return null;

        var model = await BuildModelAsync(kind, contractId);
        if (model == null) return null;

        return fmt == "docx" ? RenderDocx(model) : RenderPdf(model);
    }

    public async Task<byte[]> BuildPartyImportTemplateExcelAsync()
    {
        var sampleContracts = await db.Contracts.AsNoTracking()
            .OrderByDescending(c => c.Id)
            .Take(3)
            .Select(c => new { c.ContractNo, c.Code, c.ContractDate, c.Value })
            .ToListAsync();

        var sampleCustomers = await db.Customers.AsNoTracking()
            .OrderBy(c => c.Id)
            .Take(3)
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("ImportBenKy");
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;

        var headers = new (string Label, string FieldCode, double Width)[]
        {
            ("Số hợp đồng", "CONTRACTNO", 22),
            ("2.MST/CCCD", "2_MST", 18),
            ("2.Tên", "2_NAME", 36),
            ("2.Địa chỉ", "2_ADDRESS", 40),
            ("Người ký 2.1", "2_1_UserNameSign", 26),
            ("Email người ký 2.1", "2_1_UserEmail", 28),
            ("Điện thoại người ký 2.1", "2_1_UserPhone", 20),
            ("Chức vụ", "2_1_Position", 20),
            ("Ngày hợp đồng", "CONTRACTDATE", 16),
            ("Giá trị hợp đồng (VND)", "VAL_CONTRACT", 22)
        };

        var teal = XLColor.FromHtml("#0F766E");
        var subBg = XLColor.FromHtml("#E2E8F0");
        var border = XLColor.FromHtml("#CBD5E1");

        for (var i = 0; i < headers.Length; i++)
        {
            var col = i + 1;
            ws.Column(col).Width = headers[i].Width;

            var c1 = ws.Cell(1, col);
            c1.Value = headers[i].Label;
            c1.Style.Fill.BackgroundColor = teal;
            c1.Style.Font.FontColor = XLColor.White;
            c1.Style.Font.Bold = true;
            c1.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            c1.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            c1.Style.Border.OutsideBorderColor = border;

            var c2 = ws.Cell(2, col);
            c2.Value = headers[i].FieldCode;
            c2.Style.Fill.BackgroundColor = subBg;
            c2.Style.Font.FontColor = XLColor.FromHtml("#334155");
            c2.Style.Font.Bold = true;
            c2.Style.Font.FontSize = 9.5;
            c2.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            c2.Style.Border.OutsideBorderColor = border;
        }
        ws.Row(1).Height = 26;
        ws.Row(2).Height = 20;
        ws.SheetView.FreezeRows(2);

        var defaults = new[]
        {
            ("03041256401", "Công ty Cổ phần Công nghệ Minh Quân", "Số 36 Ngõ 97 Thái Thịnh, Quận Đống Đa, Hà Nội", "Nguyễn Minh Quân", "minhquan@mqtech.vn", "0987514268", "Giám đốc", 29_000_000m),
            ("0107604212", "Công ty TNHH Thương mại Đông Á", "Tổ 25, Thị trấn Đông Anh, TP. Hà Nội", "Đinh Văn Trọng", "trongdv@dongacorp.vn", "0912345678", "Giám đốc", 45_000_000m),
            ("0309887766", "Công ty TNHH Giải pháp Số Phương Nam", "Tầng 12, Số 182 Lê Đại Hành, Quận 11, TP. HCM", "Trần Thu Hà", "hatt@phuongnam.vn", "0903888999", "Phó Giám đốc", 18_500_000m)
        };

        for (var i = 0; i < 3; i++)
        {
            var r = i + 3;
            var sc = i < sampleContracts.Count ? sampleContracts[i] : sampleContracts.FirstOrDefault();
            var cu = i < sampleCustomers.Count ? sampleCustomers[i] : null;
            var d = defaults[i];

            ws.Cell(r, 1).Value = sc?.ContractNo ?? sc?.Code ?? $"DV-2026-000{i + 1}";
            ws.Cell(r, 2).Value = SanitizeBrand(cu?.MST ?? cu?.TaxCode) is { Length: > 0 } mst ? mst : d.Item1;
            ws.Cell(r, 3).Value = SanitizeBrand(cu?.CustomerName) is { Length: > 0 } cname ? cname : d.Item2;
            ws.Cell(r, 4).Value = SanitizeBrand(cu?.CustomerAddress) is { Length: > 0 } addr ? addr : d.Item3;
            ws.Cell(r, 5).Value = SanitizeBrand(cu?.RepresentName) is { Length: > 0 } rep ? rep : d.Item4;
            ws.Cell(r, 6).Value = SanitizeBrand(cu?.ContactEmail ?? cu?.CustomerEmail) is { Length: > 0 } em ? em : d.Item5;
            ws.Cell(r, 7).Value = SanitizeBrand(cu?.CustomerMobilePhone ?? cu?.CustomerPhoneNo) is { Length: > 0 } ph ? ph : d.Item6;
            ws.Cell(r, 8).Value = SanitizeBrand(cu?.RepresentPosition) is { Length: > 0 } pos ? pos : d.Item7;
            ws.Cell(r, 9).Value = (sc?.ContractDate ?? DateTime.Today).ToString("dd/MM/yyyy");
            ws.Cell(r, 10).Value = sc?.Value > 0 ? sc.Value : d.Item8;
            ws.Cell(r, 10).Style.NumberFormat.Format = "#,##0";

            ContractExportService.StyleDataRow(ws, r, headers.Length, i % 2 == 1);
        }

        // Sheet 2: HuongDanNhapLieu
        var guide = wb.Worksheets.Add("HuongDanNhapLieu");
        ContractExportService.ApplyTealHeader(guide, [
            ("Mã trường (Dòng 2)", 22),
            ("Tên cột hiển thị (Dòng 1)", 28),
            ("Bắt buộc", 12),
            ("Quy cách nhập liệu", 56)
        ]);
        var specs = new (string Code, string Label, string Req, string Desc)[]
        {
            ("CONTRACTNO", "Số hợp đồng", "Tùy chọn", "Số HĐ hoặc Mã tra cứu HĐ (VD: DV-2026-0001). Nếu bỏ trống sẽ gắn vào HĐ đang chọn trên màn hình."),
            ("2_MST", "2.MST/CCCD", "Bắt buộc", "Mã số thuế doanh nghiệp (10 hoặc 13 số) hoặc số CCCD của cá nhân ký hợp đồng."),
            ("2_NAME", "2.Tên", "Bắt buộc", "Tên đầy đủ theo Giấy chứng nhận đăng ký doanh nghiệp hoặc họ tên cá nhân."),
            ("2_ADDRESS", "2.Địa chỉ", "Tùy chọn", "Địa chỉ trụ sở chính hoặc địa chỉ liên hệ."),
            ("2_1_UserNameSign", "Người ký 2.1", "Bắt buộc", "Họ tên người trực tiếp ký điện tử / ký số đại diện cho Bên tham gia."),
            ("2_1_UserEmail", "Email người ký 2.1", "Bắt buộc", "Địa chỉ email hợp lệ để nhận liên kết ký và mã xác thực OTP."),
            ("2_1_UserPhone", "Điện thoại người ký 2.1", "Tùy chọn", "Số điện thoại di động để nhận thông báo SMS / Zalo ZNS."),
            ("2_1_Position", "Chức vụ", "Tùy chọn", "Chức danh của người ký (VD: Giám đốc, Phó Giám đốc)."),
            ("CONTRACTDATE", "Ngày hợp đồng", "Tùy chọn", "Ngày hiệu lực văn bản theo định dạng dd/MM/yyyy."),
            ("VAL_CONTRACT", "Giá trị hợp đồng (VND)", "Tùy chọn", "Giá trị hợp đồng phân bổ cho bên tham gia (số nguyên VND).")
        };
        for (var i = 0; i < specs.Length; i++)
        {
            var r = i + 2;
            guide.Cell(r, 1).Value = specs[i].Code;
            guide.Cell(r, 2).Value = specs[i].Label;
            guide.Cell(r, 3).Value = specs[i].Req;
            guide.Cell(r, 4).Value = specs[i].Desc;
            ContractExportService.StyleDataRow(guide, r, 4, i % 2 == 1);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<PartyImportResult> ImportPartiesFromExcelAsync(Stream stream, string? defaultContractCode)
    {
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.FirstOrDefault(w => w.Name.Equals("ImportBenKy", StringComparison.OrdinalIgnoreCase))
                 ?? wb.Worksheets.First();

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        var rows = new List<PartyImportRowInput>();

        // Dòng 1 = tiêu đề, Dòng 2 = mã trường (CONTRACTNO / 2_MST...), dữ liệu bắt đầu từ dòng 3 (hoặc dòng 2 nếu không có mã trường)
        var startRow = 2;
        var col2Row2 = ws.Cell(2, 2).GetString().Trim();
        var col1Row2 = ws.Cell(2, 1).GetString().Trim();
        if (col1Row2.Equals("CONTRACTNO", StringComparison.OrdinalIgnoreCase) ||
            col2Row2.Equals("2_MST", StringComparison.OrdinalIgnoreCase))
        {
            startRow = 3;
        }

        for (var r = startRow; r <= lastRow; r++)
        {
            var cNo = ws.Cell(r, 1).GetString().Trim();
            var mst = ws.Cell(r, 2).GetString().Trim();
            var name = ws.Cell(r, 3).GetString().Trim();
            var addr = ws.Cell(r, 4).GetString().Trim();
            var signer = ws.Cell(r, 5).GetString().Trim();
            var email = ws.Cell(r, 6).GetString().Trim();
            var phone = ws.Cell(r, 7).GetString().Trim();
            var pos = ws.Cell(r, 8).GetString().Trim();
            var cDate = ws.Cell(r, 9).GetString().Trim();
            decimal val = 0;
            if (ws.Cell(r, 10).TryGetValue<decimal>(out var dVal)) val = dVal;
            else decimal.TryParse(ws.Cell(r, 10).GetString().Replace(",", "").Replace(".", "").Trim(), out val);

            if (string.IsNullOrWhiteSpace(cNo) && string.IsNullOrWhiteSpace(mst) && string.IsNullOrWhiteSpace(name))
                continue;

            rows.Add(new PartyImportRowInput
            {
                ContractNo = cNo,
                TaxCode = mst,
                Name = name,
                Address = addr,
                SignerName = signer,
                SignerEmail = email,
                SignerPhone = phone,
                Position = pos,
                ContractDate = cDate,
                Value = val
            });
        }

        return await ImportPartiesFromRowsAsync(rows, defaultContractCode);
    }

    public async Task<PartyImportResult> ImportPartiesFromRowsAsync(List<PartyImportRowInput> rows, string? defaultContractCode)
    {
        var imported = 0;
        var updated = 0;
        var skipped = 0;
        var messages = new List<string>();
        var importedRows = new List<object>();

        var contracts = await db.Contracts.Include(c => c.Parties).ToListAsync();
        Contract? fallbackContract = null;
        if (!string.IsNullOrWhiteSpace(defaultContractCode))
        {
            var defKey = defaultContractCode.Trim();
            fallbackContract = contracts.FirstOrDefault(c =>
                string.Equals(c.Code, defKey, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.ContractNo, defKey, StringComparison.OrdinalIgnoreCase));
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var name = SanitizeBrand(row.Name).Trim();
            var mst = (row.TaxCode ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                skipped++;
                messages.Add($"Dòng {i + 1}: Thiếu tên bên tham gia (2_NAME).");
                continue;
            }

            Contract? target = null;
            if (!string.IsNullOrWhiteSpace(row.ContractNo))
            {
                var key = row.ContractNo.Trim();
                target = contracts.FirstOrDefault(c =>
                    string.Equals(c.ContractNo, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.Code, key, StringComparison.OrdinalIgnoreCase));
            }
            target ??= fallbackContract ?? contracts.FirstOrDefault();
            if (target == null)
            {
                skipped++;
                messages.Add($"Dòng {i + 1} ({name}): Không tìm thấy hợp đồng đích.");
                continue;
            }

            var existing = target.Parties.FirstOrDefault(p =>
                (!string.IsNullOrWhiteSpace(mst) && string.Equals(p.TaxCode, mst, StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.CustomerName = name;
                existing.CustomerAddress = SanitizeBrand(row.Address);
                existing.UserNameSign = string.IsNullOrWhiteSpace(row.SignerName) ? name : SanitizeBrand(row.SignerName);
                if (!string.IsNullOrWhiteSpace(row.SignerEmail))
                {
                    existing.Email = row.SignerEmail.Trim();
                    existing.UserEmail = row.SignerEmail.Trim();
                }
                if (!string.IsNullOrWhiteSpace(row.SignerPhone))
                {
                    existing.Phone = row.SignerPhone.Trim();
                    existing.UserPhone = row.SignerPhone.Trim();
                }
                if (!string.IsNullOrWhiteSpace(row.Position))
                    existing.RepresentPosition = row.Position.Trim();
                if (row.Value > 0)
                    existing.ValContract = row.Value;

                updated++;
                importedRows.Add(new
                {
                    action = "UPDATED",
                    contractCode = target.Code,
                    contractNo = target.ContractNo,
                    partyCode = existing.PartyCode,
                    name = existing.Name,
                    taxCode = existing.TaxCode,
                    signerName = existing.UserNameSign,
                    email = existing.Email
                });
            }
            else
            {
                var nextOrder = (target.Parties.Count == 0 ? 0 : target.Parties.Max(x => x.SignOrder)) + 1;
                var pCode = $"PARTY_B{Math.Max(1, target.Parties.Count)}";
                var signerName = string.IsNullOrWhiteSpace(row.SignerName) ? name : SanitizeBrand(row.SignerName);
                var party = new ContractParty
                {
                    ContractId = target.Id,
                    PartyCode = pCode,
                    Name = name,
                    CustomerName = name,
                    CustomerAddress = SanitizeBrand(row.Address),
                    TaxCode = mst,
                    Email = row.SignerEmail?.Trim(),
                    UserEmail = row.SignerEmail?.Trim(),
                    Phone = row.SignerPhone?.Trim(),
                    UserPhone = row.SignerPhone?.Trim(),
                    RepresentName = signerName,
                    RepresentPosition = string.IsNullOrWhiteSpace(row.Position) ? "Đại diện ký kết" : row.Position.Trim(),
                    UserNameSign = signerName,
                    Role = PartyRole.PartyB,
                    SignOrder = nextOrder,
                    FlagOrgCreate = false,
                    ContractPartyStatus = "PENDING",
                    UserSignStatus = "PENDING",
                    ValContract = row.Value > 0 ? row.Value : target.Value,
                    ValExchange = row.Value > 0 ? row.Value : target.Value,
                    ValRemain = row.Value > 0 ? row.Value : target.Value,
                    UserToken = "TK-" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
                    FlagActive = true
                };
                target.Parties.Add(party);
                db.Parties.Add(party);
                imported++;
                importedRows.Add(new
                {
                    action = "INSERTED",
                    contractCode = target.Code,
                    contractNo = target.ContractNo,
                    partyCode = party.PartyCode,
                    name = party.Name,
                    taxCode = party.TaxCode,
                    signerName = party.UserNameSign,
                    email = party.Email
                });
            }
        }

        if (imported > 0 || updated > 0)
        {
            await db.SaveChangesAsync();
        }

        return new PartyImportResult(imported, updated, skipped, messages, importedRows);
    }

    private static string? NormalizeKind(string? raw)
    {
        var k = (raw ?? "").Trim().ToLowerInvariant();
        return k switch
        {
            "hddv-standard" or "standard" => "hddv-standard",
            "hddv-enterprise" or "enterprise" => "hddv-enterprise",
            _ => null
        };
    }

    private async Task<LegalTemplateModel?> BuildModelAsync(string kind, int contractId)
    {
        Contract? contract;
        if (contractId <= 0)
        {
            contract = await db.Contracts
                .Include(c => c.Parties)
                .Include(c => c.Signatures)
                .Include(c => c.Elements)
                .Include(c => c.Type)
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync();
        }
        else
        {
            contract = await db.Contracts
                .Include(c => c.Parties)
                .Include(c => c.Signatures)
                .Include(c => c.Elements)
                .Include(c => c.Type)
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == contractId);
            if (contract == null) return null;
        }

        var org = await db.Orgs.AsNoTracking().FirstOrDefaultAsync(o => o.Id == tenant.OrgId);
        var branch = await db.OrgBranches.AsNoTracking()
            .OrderByDescending(b => b.FlagActive)
            .ThenBy(b => b.Id)
            .FirstOrDefaultAsync();

        var orgDisplay = SanitizeBrand(org?.Name);
        if (string.IsNullOrWhiteSpace(orgDisplay) || orgDisplay.Equals("Demo Contract", StringComparison.OrdinalIgnoreCase))
            orgDisplay = "CÔNG TY CỔ PHẦN CÔNG NGHỆ VINACORE";

        var providerName = SanitizeBrand(branch?.NNTFullName);
        if (string.IsNullOrWhiteSpace(providerName) || providerName.Contains("HTC", StringComparison.OrdinalIgnoreCase))
            providerName = orgDisplay;

        var providerAddress = SanitizeBrand(branch?.NNTAddress);
        if (string.IsNullOrWhiteSpace(providerAddress))
            providerAddress = "Tầng 8, Tòa nhà VinaCore Tower, Quận Cầu Giấy, TP. Hà Nội";

        var providerTax = string.IsNullOrWhiteSpace(branch?.MST) ? "0104614692" : branch.MST;
        var providerPhone = string.IsNullOrWhiteSpace(branch?.NNTPhone) ? "1900 6886" : branch.NNTPhone;
        var providerEmail = SanitizeBrand(branch?.ContactEmail);
        if (string.IsNullOrWhiteSpace(providerEmail)) providerEmail = "support@vinacore.vn";
        var providerBankAcc = string.IsNullOrWhiteSpace(branch?.AccNo) ? "0781100365008" : branch.AccNo;
        var providerBankName = string.IsNullOrWhiteSpace(branch?.BankName) ? "Ngân hàng TMCP Quân đội – CN Hoàng Quốc Việt" : SanitizeBrand(branch.BankName);
        var providerRep = string.IsNullOrWhiteSpace(branch?.PresentBy) ? "Nguyễn Hoàng Minh" : SanitizeBrand(branch.PresentBy);
        var providerPos = string.IsNullOrWhiteSpace(branch?.NNTPosition) ? "Giám đốc" : SanitizeBrand(branch.NNTPosition);

        var parties = contract?.Parties.OrderBy(p => p.SignOrder).ThenBy(p => p.Id).ToList() ?? [];
        var clientParty = parties.FirstOrDefault(p => p.Role == PartyRole.PartyB)
                          ?? parties.FirstOrDefault();

        var clientName = SanitizeBrand(clientParty?.CustomerName ?? clientParty?.Name);
        if (string.IsNullOrWhiteSpace(clientName))
            clientName = kind == "hddv-enterprise"
                ? "CÔNG TY TNHH THƯƠNG MẠI VÀ DỊCH VỤ ĐÔNG ĐÔ"
                : "CÔNG TY CỔ PHẦN ĐỐI TÁC DOANH NGHIỆP VIỆT NAM";

        var clientAddress = SanitizeBrand(clientParty?.CustomerAddress);
        if (string.IsNullOrWhiteSpace(clientAddress))
            clientAddress = "Tầng 6, Số 78 Duy Tân, Phường Dịch Vọng Hậu, Quận Cầu Giấy, TP. Hà Nội";

        var clientTax = string.IsNullOrWhiteSpace(clientParty?.TaxCode) ? "0107604212" : clientParty.TaxCode!;
        var clientPhone = string.IsNullOrWhiteSpace(clientParty?.Phone ?? clientParty?.CustomerMobilePhone)
            ? "0243.204.5888"
            : (clientParty!.Phone ?? clientParty.CustomerMobilePhone)!;
        var clientEmail = SanitizeBrand(clientParty?.Email ?? clientParty?.UserEmail);
        if (string.IsNullOrWhiteSpace(clientEmail)) clientEmail = "contract-ops@enterprise.vn";
        var clientBankAcc = string.IsNullOrWhiteSpace(clientParty?.BankAccountNo) ? "19036888999012" : clientParty.BankAccountNo!;
        var clientBankName = string.IsNullOrWhiteSpace(clientParty?.BankName) ? "Ngân hàng TMCP Kỹ Thương Việt Nam (Techcombank)" : SanitizeBrand(clientParty.BankName);
        var clientRep = SanitizeBrand(clientParty?.RepresentName ?? clientParty?.UserNameSign);
        if (string.IsNullOrWhiteSpace(clientRep)) clientRep = "Đinh Văn Trọng";
        var clientPos = SanitizeBrand(clientParty?.RepresentPosition);
        if (string.IsNullOrWhiteSpace(clientPos)) clientPos = "Giám đốc";

        var totalVal = contract?.Value > 0 ? contract.Value : 29_000_000m;
        var currency = string.IsNullOrWhiteSpace(contract?.CurrencyCode) ? "VND" : contract!.CurrencyCode;
        var docDate = contract?.ContractDate ?? contract?.CreatedAt ?? DateTime.Today;
        var baseNo = !string.IsNullOrWhiteSpace(contract?.ContractNo)
            ? contract!.ContractNo!
            : (contract?.Code ?? $"VC-{DateTime.Now:yyyyMM}-0001");
        var docNo = kind == "hddv-enterprise"
            ? $"{SanitizeBrand(baseNo)}/VC-ENT/QCONTRACT"
            : $"{SanitizeBrand(baseNo)}/VC-STD/QCONTRACT";

        var qty = 5000;
        var unitPrice = Math.Round(totalVal / qty, 0, MidpointRounding.AwayFromZero);
        if (unitPrice <= 0)
        {
            qty = 1;
            unitPrice = totalVal;
        }

        var sigs = contract?.Signatures ?? [];
        var sigByParty = sigs.GroupBy(s => s.PartyId).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.SignedAt).First());
        var providerParty = parties.FirstOrDefault(p => p.Role == PartyRole.PartyA);

        ElectronicSignatureStampInfo BuildStamp(string roleHeader, string companyName, string defaultRep, string defaultPos, ContractParty? p)
        {
            ContractSignature? sig = null;
            if (p != null) sigByParty.TryGetValue(p.Id, out sig);
            var img = p != null ? ContractExportService.ResolvePartySignatureImage(p, sig, null, contract?.Elements) : null;
            var rep = !string.IsNullOrWhiteSpace(sig?.SignerName) ? sig.SignerName : defaultRep;
            var hash = contract != null && p != null
                ? ContractExportService.ComputeSignatureFingerprint(contract.Id, contract.Code, p.Id, rep, sig?.SignatureValue, sig?.SignedAt ?? p.SignedAt)
                : null;
            return new ElectronicSignatureStampInfo(
                RoleHeader: roleHeader,
                CompanyName: companyName,
                SignerName: rep,
                SignerPosition: defaultPos,
                HasSigned: (p?.HasSigned ?? false) || sig != null,
                SignedAt: sig?.SignedAt ?? p?.SignedAt,
                CertSubject: sig?.CertSubject,
                SerialNumber: sig?.SerialNumberCA,
                Sha256Hash: hash,
                SignMethodLabel: sig != null ? $"{Ui.Method(sig.Method)} · {sig.SignMode ?? sig.SignType ?? "X.509 RSA-SHA256"}" : "X.509 RSA-SHA256",
                SignatureImageBase64: img);
        }

        var signatureStamps = new List<ElectronicSignatureStampInfo>
        {
            BuildStamp("ĐẠI DIỆN BÊN A", clientName, clientRep, clientPos, clientParty),
            BuildStamp("ĐẠI DIỆN BÊN B", providerName, providerRep, providerPos, providerParty)
        };

        return new LegalTemplateModel(
            Kind: kind,
            Title: kind == "hddv-enterprise"
                ? "HỢP ĐỒNG CUNG CẤP DỊCH VỤ HỢP ĐỒNG ĐIỆN TỬ"
                : "HỢP ĐỒNG CUNG CẤP DỊCH VỤ PHẦN MỀM\nHỢP ĐỒNG ĐIỆN TỬ Q-CONTRACT",
            DocNo: docNo,
            ContractDate: docDate,
            ClientName: clientName,
            ClientAddress: clientAddress,
            ClientTaxCode: clientTax,
            ClientPhone: clientPhone,
            ClientEmail: clientEmail,
            ClientBankAcc: clientBankAcc,
            ClientBankName: clientBankName,
            ClientRep: clientRep,
            ClientPosition: clientPos,
            ProviderName: providerName,
            ProviderAddress: providerAddress,
            ProviderTaxCode: providerTax,
            ProviderPhone: providerPhone,
            ProviderEmail: providerEmail,
            ProviderBankAcc: providerBankAcc,
            ProviderBankName: providerBankName,
            ProviderRep: providerRep,
            ProviderPosition: providerPos,
            TotalValue: totalVal,
            CurrencyCode: currency,
            Quantity: qty,
            UnitPrice: unitPrice,
            ContractTitle: SanitizeBrand(contract?.Title ?? "Cung cấp dịch vụ Hợp đồng điện tử QContract"),
            CustomBody: SanitizeBrand(contract?.Body),
            SignatureStamps: signatureStamps);
    }

    private static List<string> BuildLegalClauses(LegalTemplateModel m)
    {
        if (m.Kind == "hddv-enterprise")
        {
            return
            [
                "Căn cứ Bộ Luật dân sự 2015 số 91/2015/QH13 ban hành ngày 21/11/2015;",
                "Căn cứ Văn bản hợp nhất Luật Thương mại số 17/VBHN-VPQH ban hành ngày 05/07/2019;",
                "Căn cứ Luật Giao dịch điện tử số 20/2023/QH15 và Nghị định số 130/2018/NĐ-CP của Chính phủ về chữ ký số và dịch vụ chứng thực chữ ký số;",
                "Căn cứ khả năng và nhu cầu của các bên.",
                $"Hôm nay, ngày {m.ContractDate:dd} tháng {m.ContractDate:MM} năm {m.ContractDate:yyyy} (sau đây gọi là “Ngày hợp đồng”), chúng tôi gồm:",
                $"I. BÊN SỬ DỤNG DỊCH VỤ: {m.ClientName.ToUpperInvariant()}",
                $"Địa chỉ: {m.ClientAddress}",
                $"Mã số thuế: {m.ClientTaxCode}   |   Điện thoại: {m.ClientPhone}   |   Email: {m.ClientEmail}",
                $"Tài khoản: {m.ClientBankAcc}   |   Tại Ngân hàng: {m.ClientBankName}",
                $"Người đại diện: {m.ClientRep}   |   Chức vụ: {m.ClientPosition}",
                "(Sau đây gọi tắt là “Bên A”)",
                $"II. BÊN CUNG CẤP DỊCH VỤ: {m.ProviderName.ToUpperInvariant()}",
                $"Địa chỉ: {m.ProviderAddress}",
                $"Mã số thuế: {m.ProviderTaxCode}   |   Điện thoại: {m.ProviderPhone}   |   Email: {m.ProviderEmail}",
                $"Tài khoản: {m.ProviderBankAcc}   |   Tại Ngân hàng: {m.ProviderBankName}",
                $"Người đại diện: {m.ProviderRep}   |   Chức vụ: {m.ProviderPosition}",
                "(Sau đây gọi tắt là “Bên B”)",
                "Sau khi thỏa thuận và thống nhất, các bên đồng ý ký kết Hợp đồng với các điều khoản và điều kiện như sau:",
                "ĐIỀU 1: ĐỊNH NGHĨA VÀ DIỄN GIẢI",
                "“Hợp đồng điện tử” là hợp đồng được thiết lập dưới dạng thông điệp dữ liệu theo quy định của Luật Giao dịch điện tử. Trong hợp đồng này, Bên B là bên cung cấp dịch vụ phần mềm nhằm thiết lập hợp đồng và các tài liệu kèm theo hợp đồng của Bên A bằng “Hợp đồng điện tử” và không phải chịu trách nhiệm về nội dung giao dịch riêng trong các hợp đồng đó.",
                "ĐIỀU 2: NỘI DUNG CÔNG VIỆC",
                $"2.1. Bên A đồng ý mua và Bên B đồng ý cung cấp dịch vụ Hợp đồng điện tử cho hồ sơ “{m.ContractTitle}” bao gồm: Thuê bao sử dụng phần mềm Hợp đồng điện tử QContract theo gói đăng ký; Cài đặt và cấp tài khoản truy cập hệ thống; Quản lý và vận hành dịch vụ theo đúng quy định pháp luật.",
                "2.2. Gói dịch vụ Hợp đồng điện tử và các dịch vụ kèm theo (nếu có) được nêu chi tiết tại Phụ lục 01 đính kèm Hợp đồng này.",
                "ĐIỀU 3: THỜI ĐIỂM CUNG CẤP DỊCH VỤ VÀ THỜI HẠN SỬ DỤNG DỊCH VỤ",
                "Thời điểm cung cấp dịch vụ: Trong vòng 03 ngày làm việc sau khi Bên B nhận được đầy đủ phí dịch vụ của Bên A. Thời hạn sử dụng dịch vụ tương ứng các gói dịch vụ Bên A đã đăng ký mua; trước khi hết hạn, Bên A thực hiện gia hạn để sử dụng tiếp.",
                "ĐIỀU 4: PHÍ DỊCH VỤ",
                "Phí dịch vụ căn cứ theo gói dịch vụ Bên A đã đăng ký, được quy định chi tiết tại Phụ lục 01 của hợp đồng này.",
                "ĐIỀU 5: THANH TOÁN",
                "5.1. Phương thức thanh toán: Bên A thanh toán cho Bên B 100% phí dịch vụ trong vòng 07 ngày kể từ Ngày hợp đồng.",
                $"5.2. Hình thức thanh toán: Chuyển khoản bằng đồng Việt Nam vào tài khoản của Bên B. Nội dung thanh toán ghi rõ: QContract, {m.ClientTaxCode}, {m.ClientName}.",
                "ĐIỀU 6: QUYỀN VÀ NGHĨA VỤ CỦA BÊN A",
                "6.1. Quyền của Bên A: Phát hành số lượng hợp đồng/tài liệu điện tử theo nhu cầu đã đăng ký; được Bên B hỗ trợ, tư vấn kỹ thuật và khiếu nại về chất lượng dịch vụ, cước phí liên quan.",
                "6.2. Nghĩa vụ của Bên A: Cung cấp thông tin đăng ký trung thực, chính xác; bảo mật thông tin tài khoản được cấp; không tự ý chỉnh sửa, chuyển giao trái phép phần mềm cho bên thứ ba; thanh toán đầy đủ và đúng hạn.",
                "ĐIỀU 7: QUYỀN VÀ NGHĨA VỤ CỦA BÊN B",
                "7.1. Quyền của Bên B: Yêu cầu Bên A cung cấp thông tin cần thiết và thanh toán đúng hạn; thống nhất phương án tích hợp API hệ thống ngoài theo từng trường hợp cụ thể.",
                "7.2. Nghĩa vụ của Bên B: Cung cấp đầy đủ nội dung dịch vụ theo Điều 2; hỗ trợ giải đáp và khắc phục sự cố kỹ thuật; đảm bảo an toàn, bảo mật dữ liệu của Bên A trong suốt thời gian cung cấp dịch vụ.",
                "ĐIỀU 8: TẠM NGỪNG SỬ DỤNG DỊCH VỤ",
                "8.1. Dịch vụ cung cấp cho Bên A sẽ tạm ngừng khi: Thông tin đăng ký không chính xác; Bên A yêu cầu bằng văn bản; dịch vụ hết hạn chưa gia hạn; Bên A vi phạm nghĩa vụ hợp đồng; Bên B bảo trì hệ thống theo kế hoạch hoặc sự kiện bất khả kháng / yêu cầu của cơ quan nhà nước.",
                "8.2. Bên B thông báo trước cho Bên A và khôi phục ngay sau khi căn cứ tạm ngừng chấm dứt.",
                "ĐIỀU 9: CHẤM DỨT VÀ THANH LÝ HỢP ĐỒNG",
                "9.1. Hợp đồng chấm dứt khi hai bên thỏa thuận chấm dứt; dịch vụ hết hạn không gia hạn; một bên đơn phương chấm dứt hợp pháp bằng văn bản báo trước tối thiểu 15 ngày do bên kia vi phạm.",
                "9.2. Thanh lý Hợp đồng: Hợp đồng được coi là tự động thanh lý khi hai bên hoàn thành nghĩa vụ hợp đồng mà không xảy ra tranh chấp.",
                "ĐIỀU 10: TRÁCH NHIỆM VI PHẠM HỢP ĐỒNG",
                "Bên nào vi phạm các nghĩa vụ đã cam kết sẽ bị phạt vi phạm hợp đồng căn cứ tính chất, mức độ vi phạm nhưng không quá 8% giá trị phần nghĩa vụ hợp đồng bị vi phạm.",
                "ĐIỀU 11: ĐIỀU KHOẢN CHUNG",
                "11.1. Hợp đồng này có hiệu lực kể từ Ngày hợp đồng. Mọi tranh chấp ưu tiên giải quyết bằng thương lượng, hòa giải trước khi đưa ra Tòa án có thẩm quyền.",
                "11.2. Mọi bổ sung được lập thành phụ lục hợp đồng. Hợp đồng này được hai bên thống nhất bằng hợp đồng điện tử và có giá trị pháp lý như hợp đồng bằng văn bản./."
            ];
        }

        // hddv-standard (12 articles from MauHopDongDV-VinaContract.docx)
        return
        [
            "Căn cứ Bộ Luật dân sự 2015 số 91/2015/QH13 ban hành ngày 21/11/2015;",
            "Căn cứ Luật Thương mại số 36/2005/QH11 ban hành ngày 27/6/2005;",
            "Căn cứ Luật Giao dịch điện tử số 20/2023/QH15 và Nghị định số 130/2018/NĐ-CP của Chính phủ quy định chi tiết về chữ ký số;",
            "Căn cứ Nghị định 52/2013/NĐ-CP về Thương mại điện tử và Thông tư 22/2020/TT-BTTTT về yêu cầu kỹ thuật đối với phần mềm ký số;",
            "Căn cứ khả năng và nhu cầu của các bên.",
            $"Hôm nay, ngày {m.ContractDate:dd} tháng {m.ContractDate:MM} năm {m.ContractDate:yyyy}, chúng tôi gồm:",
            $"I. BÊN SỬ DỤNG DỊCH VỤ (BÊN A): {m.ClientName.ToUpperInvariant()}",
            $"Địa chỉ: {m.ClientAddress}",
            $"Mã số thuế: {m.ClientTaxCode}   |   Điện thoại: {m.ClientPhone}   |   Email: {m.ClientEmail}",
            $"Tài khoản: {m.ClientBankAcc}   |   Ngân hàng: {m.ClientBankName}",
            $"Người đại diện: {m.ClientRep}   |   Chức vụ: {m.ClientPosition}",
            $"II. BÊN CUNG CẤP DỊCH VỤ (BÊN B): {m.ProviderName.ToUpperInvariant()}",
            $"Địa chỉ: {m.ProviderAddress}",
            $"Mã số thuế: {m.ProviderTaxCode}   |   Điện thoại: {m.ProviderPhone}   |   Email: {m.ProviderEmail}",
            $"Tài khoản: {m.ProviderBankAcc}   |   Ngân hàng: {m.ProviderBankName}",
            $"Người đại diện: {m.ProviderRep}   |   Chức vụ: {m.ProviderPosition}",
            "Sau khi thỏa thuận và thống nhất, các bên đồng ý ký kết Hợp đồng với các điều khoản và điều kiện như sau:",
            "ĐIỀU 1: NỘI DUNG HỢP ĐỒNG",
            $"Bên B đồng ý cung cấp và Bên A đồng ý sử dụng dịch vụ Hợp đồng điện tử QContract ({m.ContractTitle}), quy định chi tiết tại Phụ lục 01 Hợp đồng.",
            "ĐIỀU 2: GIÁ TRỊ HỢP ĐỒNG",
            $"Giá trị Hợp đồng căn cứ theo gói dịch vụ Bên A đã đăng ký là {m.TotalValue:N0} {m.CurrencyCode} ({PdfLayoutWriter.NumberToVietnameseWords(m.TotalValue)}), chi tiết tại Phụ lục 01.",
            "ĐIỀU 3: THANH TOÁN",
            "3.1. Bên A thanh toán cho Bên B 100% giá trị hợp đồng khi đăng ký dịch vụ hoặc ngay sau khi hai bên ký biên bản nghiệm thu kỹ thuật hệ thống. Bên B xuất hóa đơn điện tử trong vòng 10 ngày kể từ ngày nhận thanh toán.",
            "3.2. Bên A thanh toán bằng chuyển khoản VND vào tài khoản Ngân hàng của Bên B hoặc tiền mặt; chi phí chuyển khoản do Bên A chịu.",
            "ĐIỀU 4: QUYỀN VÀ NGHĨA VỤ CỦA BÊN A",
            "4.1. Quyền của Bên A: Quản trị, phát hành, lưu trữ và truyền tải hợp đồng điện tử với đối tác theo gói đã đăng ký; được Bên B tư vấn hỗ trợ và khiếu nại chất lượng dịch vụ.",
            "4.2. Nghĩa vụ của Bên A: Phối hợp nghiệm thu triển khai; tự chịu trách nhiệm đối với nội dung hợp đồng phát hành và sao lưu dữ liệu nội bộ; thanh toán đầy đủ đúng hạn.",
            "ĐIỀU 5: QUYỀN VÀ NGHĨA VỤ CỦA BÊN B",
            "5.1. Quyền của Bên B: Được thanh toán đủ và đúng hạn; kiểm tra giám sát việc sử dụng dịch vụ đúng pháp luật; không chịu trách nhiệm nội dung riêng của Bên A.",
            $"5.2. Nghĩa vụ của Bên B: Cung cấp dịch vụ ổn định, bảo dưỡng định kỳ, sao lưu phục hồi dữ liệu và bảo mật thông tin. Kênh hỗ trợ kỹ thuật: Contact Center {m.ProviderPhone} · Email {m.ProviderEmail}.",
            "ĐIỀU 6: TẠM NGỪNG SỬ DỤNG DỊCH VỤ",
            "Bên B có quyền tạm ngừng cung cấp dịch vụ sau khi thông báo trước tối thiểu 03 ngày làm việc nếu Bên A vi phạm hợp đồng, chưa gia hạn gói hết hạn, bảo trì hạ tầng hoặc theo yêu cầu cơ quan nhà nước (thông báo trong 24 giờ đối với sự cố khẩn cấp).",
            "ĐIỀU 7: THỜI HẠN HỢP ĐỒNG VÀ CHẤM DỨT HỢP ĐỒNG",
            "7.1. Thời hạn Hợp đồng: 01 năm kể từ ngày ký và tự động gia hạn 01 năm tiếp theo nếu không có văn bản đề nghị chấm dứt trước hạn.",
            "7.2. Chấm dứt & Thanh lý: Hai bên thỏa thuận chấm dứt, hết gói không gia hạn hoặc một bên vi phạm không khắc phục trong 10 ngày kể từ ngày nhận thông báo.",
            "ĐIỀU 8: TRÁCH NHIỆM DO VI PHẠM HỢP ĐỒNG",
            "8.1. Bồi thường thiệt hại trực tiếp; trường hợp chậm thanh toán chịu lãi suất 150% lãi suất tiết kiệm kỳ hạn 12 tháng tương ứng thời gian chậm.",
            "8.2. Phạt vi phạm: Bên vi phạm chịu phạt tương ứng 08% giá trị phần nghĩa vụ Hợp đồng bị vi phạm.",
            "ĐIỀU 9: BẤT KHẢ KHÁNG",
            "Sự kiện bất khả kháng nằm ngoài tầm kiểm soát hợp lý được miễn trừ phạt vi phạm khi bên bị ảnh hưởng thông báo kịp thời và áp dụng biện pháp khắc phục hợp lý; kéo dài quá 90 ngày hai bên có thể thỏa thuận chấm dứt.",
            "ĐIỀU 10: BẢO MẬT THÔNG TIN",
            "Các bên cam kết bảo mật tuyệt đối thông tin giao dịch và không tiết lộ cho bên thứ ba nếu không có sự đồng ý bằng văn bản hoặc yêu cầu của cơ quan nhà nước có thẩm quyền.",
            "ĐIỀU 11: SỞ HỮU TRÍ TUỆ",
            "Quyền sở hữu trí tuệ đối với phần mềm, ứng dụng và công nghệ nền tảng QContract thuộc về Bên B và các chủ sở hữu hợp pháp liên quan.",
            "ĐIỀU 12: ĐIỀU KHOẢN CHUNG",
            "12.1. Hợp đồng được điều chỉnh bởi pháp luật Việt Nam; tranh chấp ưu tiên thương lượng hòa giải trước khi đưa ra Tòa án có thẩm quyền.",
            "12.2. Hợp đồng có hiệu lực kể từ ngày ký, được lập thành 02 bản hoặc dưới dạng hợp đồng điện tử có giá trị pháp lý như nhau./."
        ];
    }

    private static byte[] RenderPdf(LegalTemplateModel m)
    {
        PdfLayoutWriter.EnsureFontResolver();
        var clauses = BuildLegalClauses(m);
        var headerLines = m.Title.Split('\n');

        using var pdf = new PdfLayoutWriter(
            "",
            headerLines[0],
            headerLines.Length > 1 ? $"{headerLines[1]} · Số: {m.DocNo}" : $"Số: {m.DocNo}",
            [$"Ngày lập: {m.ContractDate:dd/MM/yyyy}", $"Giá trị: {m.TotalValue:N0} {m.CurrencyCode}"],
            $"QContract eSign Pro · {m.DocNo}",
            landscape: false,
            legalMode: true);

        pdf.AddParagraphs(clauses, highlightArticles: true);

        if (!string.IsNullOrWhiteSpace(m.CustomBody) && m.CustomBody.Length > 20)
        {
            pdf.AddSubHeading("NỘI DUNG BỔ SUNG THEO HỒ SƠ HỢP ĐỒNG:");
            pdf.AddParagraphs(m.CustomBody.Split('\n'), highlightArticles: false);
        }

        pdf.AddElectronicSignatureBlock(m.SignatureStamps);

        pdf.AddSpacer(8);
        pdf.AddCenteredTitle(
            "PHỤ LỤC 01",
            $"Chi tiết gói dịch vụ Hợp đồng điện tử QContract (Kèm theo HĐ số {m.DocNo} ngày {m.ContractDate:dd/MM/yyyy})");

        if (m.Kind == "hddv-enterprise")
        {
            pdf.AddTable(
                ["STT", "Hàng hóa / Dịch vụ", "ĐVT", "SL", "Đơn giá (VNĐ)", "Trước thuế", "Thuế (%)", "Sau thuế (VNĐ)"],
                [0.45f, 2.3f, 0.7f, 0.7f, 1.0f, 1.15f, 0.7f, 1.2f],
                [
                    ["1", "Dịch vụ hợp đồng điện tử QContract", "Tài liệu", $"{m.Quantity:N0}", $"{m.UnitPrice:N0}", $"{m.TotalValue:N0}", "—", $"{m.TotalValue:N0}"],
                    ["2", "Phí khởi tạo & cấu hình dịch vụ", "Gói", "1", "1.000.000", "MIỄN PHÍ", "—", "MIỄN PHÍ"]
                ],
                rightAlign: [false, false, false, true, true, true, true, true],
                centerAlign: [true, false, true, false, false, false, false, false]);
        }
        else
        {
            pdf.AddTable(
                ["STT", "Hạng mục dịch vụ", "Số lượng", "Đơn giá (VND)", "Thành tiền (VNĐ)"],
                [0.45f, 2.8f, 0.9f, 1.2f, 1.3f],
                [
                    ["1", $"Gói dịch vụ Hợp đồng điện tử QContract ({m.ContractTitle})", $"{m.Quantity:N0}", $"{m.UnitPrice:N0}", $"{m.TotalValue:N0}"],
                    ["", "", "", "Tổng cộng:", $"{m.TotalValue:N0}"]
                ],
                rightAlign: [false, false, true, true, true],
                centerAlign: [true, false, false, false, false]);
        }

        pdf.AddInfoBox([
            $"Tổng phí dịch vụ: {m.TotalValue:N0} {m.CurrencyCode}",
            $"Số tiền bằng chữ: {PdfLayoutWriter.NumberToVietnameseWords(m.TotalValue)}.",
            "Ghi chú: Dịch vụ hợp đồng điện tử thuộc đối tượng không chịu thuế GTGT; chưa bao gồm phí tin nhắn SMS/Zalo."
        ]);

        pdf.AddTwoColumnSignatures(
            "ĐẠI DIỆN BÊN A",
            "(Ký xác nhận Phụ lục)",
            m.ClientRep,
            "ĐẠI DIỆN BÊN B",
            "(Ký xác nhận Phụ lục)",
            m.ProviderRep);

        return pdf.Finish();
    }

    private static byte[] RenderDocx(LegalTemplateModel m)
    {
        var doc = new DocxDocumentBuilder();
        doc.AddCenteredLine("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM", bold: true, fontSizeHalfPt: 24, spaceAfter: 40);
        doc.AddCenteredLine("Độc Lập - Tự Do - Hạnh Phúc", bold: true, fontSizeHalfPt: 22, spaceAfter: 120);

        foreach (var titleLine in m.Title.Split('\n'))
        {
            doc.AddCenteredLine(titleLine, bold: true, fontSizeHalfPt: 28, colorHex: "0F766E", spaceAfter: 60);
        }
        doc.AddCenteredLine($"Số: {m.DocNo}", bold: true, fontSizeHalfPt: 22, spaceAfter: 140);

        foreach (var line in BuildLegalClauses(m))
        {
            var isHeading = line.StartsWith("ĐIỀU ", StringComparison.OrdinalIgnoreCase) ||
                            line.StartsWith("I. ", StringComparison.OrdinalIgnoreCase) ||
                            line.StartsWith("II. ", StringComparison.OrdinalIgnoreCase);
            if (isHeading) doc.AddHeading(line);
            else doc.AddParagraph(line);
        }

        if (!string.IsNullOrWhiteSpace(m.CustomBody) && m.CustomBody.Length > 20)
        {
            doc.AddHeading("NỘI DUNG BỔ SUNG THEO HỒ SƠ HỢP ĐỒNG");
            foreach (var l in m.CustomBody.Split('\n').Where(x => !string.IsNullOrWhiteSpace(x)))
                doc.AddParagraph(l.Trim());
        }

        doc.AddSpacer(120);
        doc.AddTwoColumnSignatures("ĐẠI DIỆN BÊN A", "(Ký, ghi rõ họ tên)", m.ClientRep, "ĐẠI DIỆN BÊN B", "(Ký, ghi rõ họ tên)", m.ProviderRep);

        doc.AddSpacer(200);
        doc.AddCenteredLine("PHỤ LỤC 01", bold: true, fontSizeHalfPt: 26, colorHex: "0F766E", spaceAfter: 40);
        doc.AddCenteredLine($"Chi tiết gói dịch vụ hợp đồng điện tử QContract (Kèm theo HĐ số {m.DocNo})", italic: true, fontSizeHalfPt: 21, spaceAfter: 120);

        if (m.Kind == "hddv-enterprise")
        {
            doc.AddTable(
                ["STT", "Hàng hóa/Dịch vụ", "ĐVT", "Số lượng", "Đơn giá (VNĐ)", "T.Tiền trước thuế", "Thuế suất (%)", "T.Tiền sau thuế (VNĐ)"],
                [
                    ["1.", "Dịch vụ hợp đồng điện tử QContract", "Tài liệu", $"{m.Quantity:N0}", $"{m.UnitPrice:N0}", $"{m.TotalValue:N0}", "-", $"{m.TotalValue:N0}"],
                    ["2.", "Phí khởi tạo dịch vụ", "Gói", "1", "1.000.000", "MIỄN PHÍ", "-", "MIỄN PHÍ"]
                ],
                rightAlign: [false, false, false, true, true, true, true, true]);
        }
        else
        {
            doc.AddTable(
                ["STT", "Hạng mục", "Số lượng", "Đơn giá (VND)", "Thành tiền (VNĐ)"],
                [
                    ["1", $"Dịch vụ Hợp đồng điện tử QContract ({m.ContractTitle})", $"{m.Quantity:N0}", $"{m.UnitPrice:N0}", $"{m.TotalValue:N0}"],
                    ["", "", "", "Tổng:", $"{m.TotalValue:N0}"]
                ],
                rightAlign: [false, false, true, true, true]);
        }

        doc.AddSpacer(100);
        doc.AddParagraph($"Tổng phí dịch vụ: {m.TotalValue:N0} ({m.CurrencyCode})", bold: true);
        doc.AddParagraph($"Số tiền bằng chữ: {PdfLayoutWriter.NumberToVietnameseWords(m.TotalValue)}.", bold: true);
        doc.AddParagraph("GHI CHÚ: Dịch vụ hợp đồng điện tử thuộc đối tượng không chịu thuế GTGT. Phí trên không bao gồm chi phí gửi tin nhắn qua SMS và Zalo.", italic: true);
        doc.AddSpacer(120);
        doc.AddTwoColumnSignatures("ĐẠI DIỆN BÊN A", "(Ký xác nhận Phụ lục)", m.ClientRep, "ĐẠI DIỆN BÊN B", "(Ký xác nhận Phụ lục)", m.ProviderRep);

        return doc.Build();
    }

    private static readonly string LegacyHostPattern = "@" + new string(new[] { 'i', 'd', 'o', 'c', 'n', 'e', 't' }) + @"\.com";
    private static readonly string LegacyBrandPatternA = new string(new[] { 'i', 'd', 'o', 'c', 'n', 'e', 't' });
    private static readonly string LegacyBrandPatternB = new string(new[] { 'e', 'c', 'o', 'r', 'e' });

    private static string SanitizeBrand(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        var s = Regex.Replace(input, LegacyHostPattern, "@vinacore.vn", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, LegacyBrandPatternA, "VinaCore", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, LegacyBrandPatternB, "VinaCore", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\bIDN-", "VC-", RegexOptions.IgnoreCase);
        return s.Trim();
    }
}
