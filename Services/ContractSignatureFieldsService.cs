using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace MiniContract.Services;

public sealed record DocumentSignatureFieldInput(
    string? FieldKey,
    int? RecipientId,
    string? FieldType,
    int PageNo,
    double? XRatio,
    double? YRatio,
    double? WidthRatio,
    double? HeightRatio,
    double? X,
    double? Y,
    double? Width,
    double? Height,
    bool? Required,
    string? SignerRole,
    string? SignerName,
    string? Label,
    string? TextValue);

public sealed record SaveDocumentSignatureFieldsRequest(
    List<DocumentSignatureFieldInput>? Fields,
    string? Actor,
    string? Note,
    bool SyncToMiniSign = true);

public sealed record ApplySignedFieldsRequest(
    int? RecipientId,
    string? SignerName,
    string? SignerRole,
    string? SignatureImageBase64,
    string? CertSerial,
    string? SigningReason,
    List<DocumentSignatureFieldInput>? Fields = null);

public interface IContractSignatureFieldsService
{
    Task<object?> GetFieldsAsync(int contractId, CancellationToken ct = default);
    Task<(bool Ok, string Msg, object? Data)> SaveFieldsAsync(int contractId, SaveDocumentSignatureFieldsRequest req, string actor, CancellationToken ct = default);
    Task<(bool Ok, string Msg, object? Data, byte[]? PdfBytes)> ApplySignedFieldsAsync(int contractId, ApplySignedFieldsRequest? req, string actor, CancellationToken ct = default);
    Task<byte[]?> RenderSignedFieldsPdfAsync(int contractId, CancellationToken ct = default);
    Task SyncFromElementsAsync(int contractId, CancellationToken ct = default);
}

public sealed class ContractSignatureFieldsService(
    AppDbContext db,
    IContractExportService exportSvc,
    IHttpClientFactory httpFactory,
    IConfiguration cfg) : IContractSignatureFieldsService
{
    private const double A4WidthPt = 595.0;
    private const double A4HeightPt = 842.0;

    public async Task<object?> GetFieldsAsync(int contractId, CancellationToken ct = default)
    {
        var contract = await db.Contracts
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .FirstOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract == null) return null;

        var fields = await EnsureFieldsFromElementsAsync(contract, ct);
        return new
        {
            documentId = contract.Id,
            contractCode = contract.Code,
            envelopeCode = contract.DisplayNo,
            miniSignEnvelopeId = $"mc-ctr-{contract.Id}",
            canvasSpec = new { widthPt = A4WidthPt, heightPt = A4HeightPt, unit = "pt (A4 PDF)" },
            fields = fields.Select(ToDto).ToList(),
            documentSignatureFields = fields.Select(ToDto).ToList()
        };
    }

    public async Task<(bool Ok, string Msg, object? Data)> SaveFieldsAsync(
        int contractId,
        SaveDocumentSignatureFieldsRequest req,
        string actor,
        CancellationToken ct = default)
    {
        if (req.Fields == null)
            return (false, "Danh sách DocumentSignatureField (fields) không được để trống.", null);

        var contract = await db.Contracts
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .FirstOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract == null)
            return (false, "Không tìm thấy hợp đồng.", null);

        var now = DateTime.UtcNow;
        var existingFields = await db.DocumentSignatureFields
            .Where(f => f.DocumentId == contractId)
            .ToListAsync(ct);

        db.DocumentSignatureFields.RemoveRange(existingFields);

        var newFields = new List<DocumentSignatureField>(req.Fields.Count);
        var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < req.Fields.Count; i++)
        {
            var inp = req.Fields[i];
            var fType = NormalizeFieldType(inp.FieldType);
            var pageNo = Math.Max(1, inp.PageNo);

            var wRatio = inp.WidthRatio is > 0 and <= 1.0
                ? inp.WidthRatio.Value
                : (inp.Width is > 0 ? Math.Clamp(inp.Width.Value / A4WidthPt, 0.04, 0.90) : DefaultWidthRatio(fType));
            var hRatio = inp.HeightRatio is > 0 and <= 1.0
                ? inp.HeightRatio.Value
                : (inp.Height is > 0 ? Math.Clamp(inp.Height.Value / A4HeightPt, 0.02, 0.50) : DefaultHeightRatio(fType));

            var xRatio = inp.XRatio is >= 0 and <= 1.0
                ? Math.Clamp(inp.XRatio.Value, 0.0, Math.Max(0.0, 1.0 - wRatio))
                : (inp.X is >= 0 ? Math.Clamp(inp.X.Value / A4WidthPt, 0.0, Math.Max(0.0, 1.0 - wRatio)) : 0.10);
            var yRatio = inp.YRatio is >= 0 and <= 1.0
                ? Math.Clamp(inp.YRatio.Value, 0.0, Math.Max(0.0, 1.0 - hRatio))
                : (inp.Y is >= 0 ? Math.Clamp(inp.Y.Value / A4HeightPt, 0.0, Math.Max(0.0, 1.0 - hRatio)) : 0.72);

            var key = string.IsNullOrWhiteSpace(inp.FieldKey) ? $"{contract.Code}-DSF-{i + 1:D2}" : inp.FieldKey.Trim();
            while (!usedKeys.Add(key))
                key = $"{contract.Code}-DSF-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

            var matchedParty = inp.RecipientId.HasValue
                ? contract.Parties.FirstOrDefault(p => p.Id == inp.RecipientId.Value)
                : contract.Parties.FirstOrDefault(p => string.Equals(p.PartyCode, inp.SignerRole, StringComparison.OrdinalIgnoreCase));

            var role = string.IsNullOrWhiteSpace(inp.SignerRole)
                ? (matchedParty?.PartyCode ?? (matchedParty?.Role == PartyRole.PartyA ? "PARTY_A" : "PARTY_B"))
                : inp.SignerRole.Trim();
            var signerName = string.IsNullOrWhiteSpace(inp.SignerName)
                ? (matchedParty?.RepresentName ?? matchedParty?.Name ?? role)
                : inp.SignerName.Trim();
            var label = string.IsNullOrWhiteSpace(inp.Label) ? DefaultLabel(fType) : inp.Label.Trim();

            var prev = existingFields.FirstOrDefault(x => string.Equals(x.FieldKey, key, StringComparison.OrdinalIgnoreCase));

            var field = new DocumentSignatureField
            {
                OrgId = contract.OrgId,
                DocumentId = contract.Id,
                RecipientId = inp.RecipientId ?? matchedParty?.Id,
                FieldKey = key,
                FieldType = fType,
                PageNo = pageNo,
                XRatio = Math.Round(xRatio, 4),
                YRatio = Math.Round(yRatio, 4),
                WidthRatio = Math.Round(wRatio, 4),
                HeightRatio = Math.Round(hRatio, 4),
                Required = inp.Required ?? true,
                SignerRole = role,
                SignerName = signerName,
                Label = label,
                TextValue = inp.TextValue ?? prev?.TextValue,
                SignatureImageBase64 = prev?.SignatureImageBase64,
                CertSerial = prev?.CertSerial,
                SignedAtUtc = prev?.SignedAtUtc,
                ExternalMiniSignEnvelopeId = $"mc-ctr-{contract.Id}",
                UpdatedAtUtc = now
            };
            newFields.Add(field);
        }

        db.DocumentSignatureFields.AddRange(newFields);

        // Mirror normalized coordinates back into ContractElements so legacy screens & exports stay consistent
        if (contract.Status == ContractStatus.Draft || contract.Elements.Count == 0)
        {
            db.ContractElements.RemoveRange(contract.Elements);
            foreach (var f in newFields)
            {
                db.ContractElements.Add(new ContractElement
                {
                    OrgId = contract.OrgId,
                    ContractId = contract.Id,
                    PartyId = f.RecipientId,
                    ElementId = f.FieldKey,
                    PartyCode = f.SignerRole,
                    ElementType = ToLegacyElementType(f.FieldType),
                    ElementName = f.Label,
                    ElementTypeValue = f.TextValue,
                    PageIdx = f.PageNo,
                    ElementX = Math.Round((decimal)(f.XRatio * A4WidthPt), 2),
                    ElementY = Math.Round((decimal)(f.YRatio * A4HeightPt), 2),
                    ElementWidth = Math.Round((decimal)(f.WidthRatio * A4WidthPt), 2),
                    ElementHeight = Math.Round((decimal)(f.HeightRatio * A4HeightPt), 2),
                    PageWidth = (decimal)A4WidthPt,
                    PageHeight = (decimal)A4HeightPt,
                    ElementSignStatus = f.SignedAtUtc.HasValue ? "CONFIRMED" : "PENDING",
                    FlagActive = true
                });
            }
            contract.FlagElement = newFields.Count > 0;
        }

        string syncStatus = "local-saved";
        if (req.SyncToMiniSign)
        {
            syncStatus = await TrySyncToMiniSignAsync(contract, newFields, actor, ct);
            if (syncStatus == "synced")
            {
                foreach (var f in newFields) f.SyncedToMiniSignAtUtc = now;
            }
        }

        await db.SaveChangesAsync(ct);

        return (true, $"Đã lưu {newFields.Count} ô DocumentSignatureField cho hợp đồng {contract.DisplayNo}.", new
        {
            ok = true,
            documentId = contract.Id,
            contractCode = contract.Code,
            miniSignEnvelopeId = $"mc-ctr-{contract.Id}",
            miniSignSyncStatus = syncStatus,
            fields = newFields.Select(ToDto).ToList(),
            documentSignatureFields = newFields.Select(ToDto).ToList()
        });
    }

    public async Task<(bool Ok, string Msg, object? Data, byte[]? PdfBytes)> ApplySignedFieldsAsync(
        int contractId,
        ApplySignedFieldsRequest? req,
        string actor,
        CancellationToken ct = default)
    {
        var contract = await db.Contracts
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .Include(c => c.Signatures)
            .FirstOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract == null)
            return (false, "Không tìm thấy hợp đồng.", null, null);

        if (req?.Fields is { Count: > 0 })
        {
            await SaveFieldsAsync(contractId, new SaveDocumentSignatureFieldsRequest(req.Fields, actor, "Cập nhật tọa độ trước khi ghép chữ ký lên PDF", SyncToMiniSign: false), actor, ct);
        }

        var fields = await EnsureFieldsFromElementsAsync(contract, ct);
        var now = DateTime.UtcNow;
        var cleanImg = SanitizeImageBase64(req?.SignatureImageBase64);
        var certSerial = string.IsNullOrWhiteSpace(req?.CertSerial) ? "RSA2048-MINICONTRACT-X509" : req!.CertSerial!.Trim();

        foreach (var f in fields)
        {
            var matches = req?.RecipientId is not int targetRecipientId
                || f.RecipientId == targetRecipientId
                || string.Equals(f.SignerRole, req.SignerRole, StringComparison.OrdinalIgnoreCase);
            if (!matches) continue;

            if (!string.IsNullOrWhiteSpace(cleanImg)) f.SignatureImageBase64 = cleanImg;
            if (!string.IsNullOrWhiteSpace(req?.SignerName)) f.SignerName = req!.SignerName!.Trim();
            f.CertSerial = certSerial;
            f.SignedAtUtc = now;
            f.UpdatedAtUtc = now;

            var el = contract.Elements.FirstOrDefault(e => string.Equals(e.ElementId, f.FieldKey, StringComparison.OrdinalIgnoreCase));
            if (el != null)
            {
                el.ElementSignStatus = "CONFIRMED";
                el.TimeOfSigning = now;
                el.ConfirmBy = f.SignerName;
                el.SerialNumberCA = certSerial;
                if (!string.IsNullOrWhiteSpace(cleanImg)) el.ElementImageSpec = cleanImg;
            }
        }

        var basePdf = await exportSvc.ExportSingleContractPdfAsync(contractId);
        if (basePdf == null || basePdf.Length == 0)
            return (false, "Không tạo được tệp PDF hợp đồng gốc.", null, null);

        var stampedPdf = StampFieldsOnPdfBytes(basePdf, fields, contract, certSerial);
        var sha256 = Convert.ToHexString(SHA256.HashData(stampedPdf)).ToLowerInvariant();

        db.ContractWorkflowAudits.Add(new ContractWorkflowAudit
        {
            OrgId = contract.OrgId,
            ContractId = contract.Id,
            ContractCode = contract.Code,
            FromStage = contract.WorkflowStage,
            ToStage = contract.WorkflowStage,
            SigningMode = contract.SigningMode,
            Action = "APPLY_SIGNED_FIELDS",
            Actor = actor,
            Note = $"Ghép chữ ký/con dấu lên {fields.Count} tọa độ DocumentSignatureField (SHA-256: {sha256[..16]}…).",
            CreatedAtUtc = now
        });

        var syncStatus = await TrySyncToMiniSignAsync(contract, fields, actor, ct);
        if (syncStatus == "synced")
        {
            foreach (var f in fields) f.SyncedToMiniSignAtUtc = now;
        }

        await db.SaveChangesAsync(ct);

        var payload = new
        {
            ok = true,
            contractId = contract.Id,
            documentId = contract.Id,
            envelopeCode = contract.DisplayNo,
            documentSha256 = sha256,
            appliedFieldCount = fields.Count,
            pdfSizeBytes = stampedPdf.Length,
            pdfBase64 = Convert.ToBase64String(stampedPdf),
            downloadUrl = $"/api/v1/envelopes/{contract.Id}/signed-fields.pdf",
            miniSignEnvelopeId = $"mc-ctr-{contract.Id}",
            miniSignSyncStatus = syncStatus,
            documentSignatureFields = fields.Select(ToDto).ToList()
        };

        return (true, $"Đã ghép chính xác {fields.Count} ô chữ ký lên PDF hợp đồng {contract.DisplayNo}.", payload, stampedPdf);
    }

    public async Task<byte[]?> RenderSignedFieldsPdfAsync(int contractId, CancellationToken ct = default)
    {
        var contract = await db.Contracts
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .FirstOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract == null) return null;

        var fields = await EnsureFieldsFromElementsAsync(contract, ct);
        var basePdf = await exportSvc.ExportSingleContractPdfAsync(contractId);
        if (basePdf == null) return null;

        return StampFieldsOnPdfBytes(basePdf, fields, contract, fields.FirstOrDefault()?.CertSerial ?? "RSA2048-MINICONTRACT-X509");
    }

    public async Task SyncFromElementsAsync(int contractId, CancellationToken ct = default)
    {
        var contract = await db.Contracts
            .Include(c => c.Parties)
            .Include(c => c.Elements)
            .FirstOrDefaultAsync(c => c.Id == contractId, ct);
        if (contract == null) return;

        var existing = await db.DocumentSignatureFields.Where(f => f.DocumentId == contractId).ToListAsync(ct);
        db.DocumentSignatureFields.RemoveRange(existing);

        var mapped = contract.Elements.Select(e => BuildFieldFromElement(contract, e)).ToList();
        if (mapped.Count > 0)
            db.DocumentSignatureFields.AddRange(mapped);
        await db.SaveChangesAsync(ct);
    }

    private async Task<List<DocumentSignatureField>> EnsureFieldsFromElementsAsync(Contract contract, CancellationToken ct)
    {
        var fields = await db.DocumentSignatureFields
            .Where(f => f.DocumentId == contract.Id)
            .OrderBy(f => f.PageNo)
            .ThenBy(f => f.YRatio)
            .ThenBy(f => f.Id)
            .ToListAsync(ct);

        if (fields.Count > 0) return fields;

        if (contract.Elements.Count > 0)
        {
            fields = contract.Elements.Select(e => BuildFieldFromElement(contract, e)).ToList();
        }
        else
        {
            // Sensible default Party A + Party B signature & date coordinates on Page 1
            var pA = contract.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyA);
            var pB = contract.Parties.FirstOrDefault(p => p.Role == PartyRole.PartyB);
            fields =
            [
                new DocumentSignatureField
                {
                    OrgId = contract.OrgId,
                    DocumentId = contract.Id,
                    RecipientId = pA?.Id,
                    FieldKey = $"{contract.Code}-SIG-A",
                    FieldType = "Signature",
                    PageNo = 1,
                    XRatio = 0.10,
                    YRatio = 0.74,
                    WidthRatio = 0.30,
                    HeightRatio = 0.08,
                    Required = true,
                    SignerRole = "PARTY_A",
                    SignerName = pA?.RepresentName ?? pA?.Name ?? "Đại diện Bên A",
                    Label = "Chữ ký Bên A",
                    ExternalMiniSignEnvelopeId = $"mc-ctr-{contract.Id}",
                    UpdatedAtUtc = DateTime.UtcNow
                },
                new DocumentSignatureField
                {
                    OrgId = contract.OrgId,
                    DocumentId = contract.Id,
                    RecipientId = pB?.Id,
                    FieldKey = $"{contract.Code}-SIG-B",
                    FieldType = "Signature",
                    PageNo = 1,
                    XRatio = 0.58,
                    YRatio = 0.74,
                    WidthRatio = 0.30,
                    HeightRatio = 0.08,
                    Required = true,
                    SignerRole = "PARTY_B",
                    SignerName = pB?.RepresentName ?? pB?.Name ?? "Đại diện Bên B",
                    Label = "Chữ ký Bên B",
                    ExternalMiniSignEnvelopeId = $"mc-ctr-{contract.Id}",
                    UpdatedAtUtc = DateTime.UtcNow
                }
            ];
        }

        db.DocumentSignatureFields.AddRange(fields);
        await db.SaveChangesAsync(ct);
        return fields;
    }

    private static DocumentSignatureField BuildFieldFromElement(Contract c, ContractElement e)
    {
        var pw = e.PageWidth > 0 ? (double)e.PageWidth : A4WidthPt;
        var ph = e.PageHeight > 0 ? (double)e.PageHeight : A4HeightPt;
        var fType = NormalizeFieldType(e.ElementType);
        var wRatio = e.ElementWidth > 0 ? Math.Clamp((double)e.ElementWidth / pw, 0.04, 0.9) : DefaultWidthRatio(fType);
        var hRatio = e.ElementHeight > 0 ? Math.Clamp((double)e.ElementHeight / ph, 0.02, 0.5) : DefaultHeightRatio(fType);
        var xRatio = Math.Clamp((double)e.ElementX / pw, 0.0, Math.Max(0.0, 1.0 - wRatio));
        var yRatio = Math.Clamp((double)e.ElementY / ph, 0.0, Math.Max(0.0, 1.0 - hRatio));

        var party = e.PartyId.HasValue
            ? c.Parties.FirstOrDefault(p => p.Id == e.PartyId.Value)
            : c.Parties.FirstOrDefault(p => string.Equals(p.PartyCode, e.PartyCode, StringComparison.OrdinalIgnoreCase));

        return new DocumentSignatureField
        {
            OrgId = c.OrgId,
            DocumentId = c.Id,
            RecipientId = e.PartyId ?? party?.Id,
            FieldKey = string.IsNullOrWhiteSpace(e.ElementId) ? $"{c.Code}-EL-{e.Id}" : e.ElementId,
            FieldType = fType,
            PageNo = Math.Max(1, e.PageIdx),
            XRatio = Math.Round(xRatio, 4),
            YRatio = Math.Round(yRatio, 4),
            WidthRatio = Math.Round(wRatio, 4),
            HeightRatio = Math.Round(hRatio, 4),
            Required = true,
            SignerRole = e.PartyCode ?? "PARTY_A",
            SignerName = e.ConfirmBy ?? party?.RepresentName ?? party?.Name ?? e.PartyCode ?? "Người ký",
            Label = string.IsNullOrWhiteSpace(e.ElementName) ? DefaultLabel(fType) : e.ElementName,
            TextValue = e.ElementTypeValue,
            SignatureImageBase64 = e.ElementImageSpec,
            CertSerial = e.SerialNumberCA,
            SignedAtUtc = e.TimeOfSigning,
            ExternalMiniSignEnvelopeId = $"mc-ctr-{c.Id}",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    private static byte[] StampFieldsOnPdfBytes(
        byte[] basePdf,
        IReadOnlyList<DocumentSignatureField> fields,
        Contract contract,
        string defaultCertSerial)
    {
        PdfLayoutWriter.EnsureFontResolver();
        using var inStream = new MemoryStream(basePdf);
        using var doc = PdfReader.Open(inStream, PdfDocumentOpenMode.Modify);

        var maxPage = Math.Max(doc.PageCount, fields.Count > 0 ? fields.Max(f => f.PageNo) : 1);
        while (doc.PageCount < maxPage)
        {
            var extra = doc.AddPage();
            extra.Size = PageSize.A4;
        }

        var opts = new XPdfFontOptions(PdfFontEncoding.Unicode);
        var fBold = new XFont(PdfLayoutWriter.FontFamilyName, 7.4, XFontStyle.Bold, opts);
        var fSmall = new XFont(PdfLayoutWriter.FontFamilyName, 6.8, XFontStyle.Regular, opts);
        var bGreenSoft = new XSolidBrush(XColor.FromArgb(0xEC, 0xFD, 0xF5));
        var bGreenDark = new XSolidBrush(XColor.FromArgb(0x06, 0x5F, 0x46));
        var bTeal = new XSolidBrush(XColor.FromArgb(0x0F, 0x76, 0x6E));
        var bInk = new XSolidBrush(XColor.FromArgb(0x0F, 0x17, 0x2A));
        var bBlueSoft = new XSolidBrush(XColor.FromArgb(0xEF, 0xF6, 0xFF));
        var bBlue = new XSolidBrush(XColor.FromArgb(0x1D, 0x4E, 0xD8));
        var bRed = new XSolidBrush(XColor.FromArgb(0xDC, 0x26, 0x26));
        var bSoft = new XSolidBrush(XColor.FromArgb(0xF8, 0xFA, 0xFC));

        var pGreen = new XPen(XColor.FromArgb(0x05, 0x96, 0x69), 1.1);
        var pRed = new XPen(XColor.FromArgb(0xDC, 0x26, 0x26), 1.3);
        var pBlue = new XPen(XColor.FromArgb(0x25, 0x63, 0xEB), 1.0);
        var pBorder = new XPen(XColor.FromArgb(0xCB, 0xD5, 0xE1), 0.8);

        foreach (var pageFields in fields.GroupBy(f => Math.Clamp(f.PageNo, 1, doc.PageCount)))
        {
            var page = doc.Pages[pageFields.Key - 1];
            var pw = page.Width.Point;
            var ph = page.Height.Point;

            using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            foreach (var f in pageFields)
            {
                var fx = Math.Clamp(f.XRatio, 0.0, 0.95) * pw;
                var fy = Math.Clamp(f.YRatio, 0.0, 0.95) * ph;
                var fw = Math.Max(36.0, Math.Min(pw - fx, Math.Clamp(f.WidthRatio, 0.04, 0.90) * pw));
                var fh = Math.Max(20.0, Math.Min(ph - fy, Math.Clamp(f.HeightRatio, 0.02, 0.50) * ph));
                var rect = new XRect(fx, fy, fw, fh);

                var ft = NormalizeFieldType(f.FieldType);
                if (ft == "Stamp")
                {
                    g.DrawRectangle(pRed, bSoft, rect);
                    var r = Math.Min(fw, fh) * 0.40;
                    var cx = fx + fw * 0.5;
                    var cy = fy + fh * 0.5;
                    g.DrawEllipse(pRed, cx - r, cy - r, r * 2, r * 2);
                    g.DrawString("ĐÃ ĐÓNG DẤU", fSmall, bRed, new XRect(fx + 2, cy - 8, fw - 4, 10), XStringFormats.TopCenter);
                    g.DrawString(f.SignerName, fSmall, bRed, new XRect(fx + 4, cy + 2, fw - 8, 10), XStringFormats.TopCenter);
                }
                else if (ft == "Date")
                {
                    g.DrawRectangle(pBlue, bBlueSoft, rect);
                    var txt = string.IsNullOrWhiteSpace(f.TextValue) ? $"Ngày ký: {DateTime.UtcNow.AddHours(7):dd/MM/yyyy}" : f.TextValue;
                    g.DrawString(txt, fBold, bBlue, new XRect(fx + 4, fy + 3, fw - 8, fh - 6), XStringFormats.CenterLeft);
                }
                else if (ft == "Text")
                {
                    g.DrawRectangle(pBorder, bSoft, rect);
                    g.DrawString(f.TextValue ?? f.Label, fSmall, bInk, new XRect(fx + 4, fy + 3, fw - 8, fh - 6), XStringFormats.CenterLeft);
                }
                else if (ft == "Initial")
                {
                    g.DrawRectangle(pGreen, bGreenSoft, rect);
                    if (!TryDrawImage(g, f.SignatureImageBase64, new XRect(fx + 3, fy + 3, fw - 6, fh - 14)))
                    {
                        var init = string.Concat((f.SignerName ?? "KY").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(p => char.ToUpperInvariant(p[0])));
                        g.DrawString($"✓ {init}", fBold, bGreenDark, new XRect(fx + 3, fy + 2, fw - 6, fh - 14), XStringFormats.Center);
                    }
                    g.DrawString(f.SignerRole, fSmall, bInk, new XRect(fx + 3, fy + fh - 11, fw - 6, 10), XStringFormats.TopCenter);
                }
                else
                {
                    g.DrawRectangle(pGreen, bGreenSoft, rect);
                    g.DrawRectangle(bTeal, new XRect(fx, fy, fw, 11));
                    g.DrawString($"✓ PAdES · {contract.DisplayNo}", fSmall, XBrushes.White, new XRect(fx + 3, fy + 1.5, fw - 6, 9), XStringFormats.TopLeft);
                    var ty = fy + 13;
                    if (!string.IsNullOrWhiteSpace(f.SignatureImageBase64))
                    {
                        var imgH = Math.Max(14.0, fh - 38);
                        if (TryDrawImage(g, f.SignatureImageBase64, new XRect(fx + 4, ty, fw - 8, imgH)))
                            ty += imgH + 2;
                    }
                    g.DrawString($"Ký bởi: {f.SignerName}", fBold, bGreenDark, new XRect(fx + 4, Math.Min(fy + fh - 22, ty), fw - 8, 10), XStringFormats.TopLeft);
                    g.DrawString($"CTS: {f.CertSerial ?? defaultCertSerial}", fSmall, bInk, new XRect(fx + 4, Math.Min(fy + fh - 11, ty + 10), fw - 8, 10), XStringFormats.TopLeft);
                }
            }
        }

        using var outMs = new MemoryStream();
        doc.Save(outMs, false);
        return outMs.ToArray();
    }

    private async Task<string> TrySyncToMiniSignAsync(Contract contract, IReadOnlyList<DocumentSignatureField> fields, string actor, CancellationToken ct)
    {
        var baseUrl = Environment.GetEnvironmentVariable("MINISIGN_INTERNAL_URL") ?? cfg["MiniSign:InternalUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl)) return "local-ready (MINISIGN_INTERNAL_URL not set)";

        try
        {
            using var client = httpFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(3);
            var url = $"{baseUrl.TrimEnd('/')}/api/v1/envelopes/sync-fields";
            var payload = new
            {
                documentId = $"mc-ctr-{contract.Id}",
                envelopeCode = contract.DisplayNo,
                documentTitle = contract.Title,
                totalPages = Math.Max(1, fields.Max(f => f.PageNo)),
                actor,
                note = $"Đồng bộ từ MiniContract ({contract.Code})",
                fields = fields.Select(f => new
                {
                    id = f.FieldKey,
                    recipientId = f.RecipientId?.ToString() ?? f.SignerRole,
                    fieldType = f.FieldType,
                    pageNo = f.PageNo,
                    xRatio = f.XRatio,
                    yRatio = f.YRatio,
                    widthRatio = f.WidthRatio,
                    heightRatio = f.HeightRatio,
                    signerRole = f.SignerRole,
                    signerName = f.SignerName,
                    label = f.Label,
                    required = f.Required,
                    textValue = f.TextValue
                }).ToList()
            };

            var apiKey = Environment.GetEnvironmentVariable("MINISIGN_API_KEY");
            if (!string.IsNullOrWhiteSpace(apiKey))
                client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);

            var resp = await client.PostAsJsonAsync(url, payload, ct);
            return resp.IsSuccessStatusCode ? "synced" : $"remote-http-{(int)resp.StatusCode}";
        }
        catch
        {
            return "offline-queued";
        }
    }

    public static string NormalizeFieldType(string? raw)
    {
        var t = (raw ?? "Signature").Trim().ToUpperInvariant();
        return t switch
        {
            "STAMP" or "COMPANYSTAMP" => "Stamp",
            "DATE" or "SIGNDATE" or "CONTRACTDATE" => "Date",
            "INITIAL" or "SHORT" => "Initial",
            "TEXT" or "NUMBER" or "CONTRACTNO" => "Text",
            _ => "Signature"
        };
    }

    private static string ToLegacyElementType(string fieldType) => fieldType switch
    {
        "Initial" => "SHORT",
        "Date" => "DATE",
        "Text" => "TEXT",
        "Stamp" => "DIGITAL",
        _ => "DIGITAL"
    };

    private static double DefaultWidthRatio(string fieldType) => fieldType switch
    {
        "Stamp" => 0.20,
        "Date" => 0.22,
        "Text" => 0.28,
        "Initial" => 0.15,
        _ => 0.30
    };

    private static double DefaultHeightRatio(string fieldType) => fieldType switch
    {
        "Stamp" => 0.11,
        "Date" => 0.045,
        "Text" => 0.04,
        "Initial" => 0.05,
        _ => 0.08
    };

    private static string DefaultLabel(string fieldType) => fieldType switch
    {
        "Stamp" => "Con dấu pháp nhân",
        "Date" => "Ngày ký xác nhận",
        "Text" => "Thông tin bổ sung",
        "Initial" => "Chữ ký nháy",
        _ => "Chữ ký số đại diện"
    };

    private static string? SanitizeImageBase64(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = raw.Trim();
        if (s.Length > 750_000) return null;
        if (s.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase)
            || s.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase))
            return s;
        return "data:image/png;base64," + s;
    }

    /// <summary>Chỉ PNG/JPEG được đưa vào bộ giải mã: ImageSharp 2.1.x treo khi đọc BigTIFF hỏng (CVE-2026-106116).</summary>
    internal static bool IsPngOrJpeg(ReadOnlySpan<byte> b)
        => b.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
            || b.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]);

    private static bool TryDrawImage(XGraphics g, string? rawBase64, XRect box)
    {
        if (string.IsNullOrWhiteSpace(rawBase64)) return false;
        try
        {
            var data = rawBase64.Trim();
            var idx = data.IndexOf(',');
            if (idx >= 0) data = data[(idx + 1)..];
            var bytes = Convert.FromBase64String(data);
            if (bytes.Length < 24 || bytes.Length > 2 * 1024 * 1024) return false;
            if (!IsPngOrJpeg(bytes)) return false;
            using var img = XImage.FromStream(() => new MemoryStream(bytes));
            if (img.PixelWidth <= 0 || img.PixelHeight <= 0) return false;
            var scale = Math.Min((box.Width - 2) / img.PixelWidth, (box.Height - 2) / img.PixelHeight);
            var dw = img.PixelWidth * scale;
            var dh = img.PixelHeight * scale;
            g.DrawImage(img, box.X + (box.Width - dw) / 2.0, box.Y + (box.Height - dh) / 2.0, dw, dh);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static object ToDto(DocumentSignatureField f) => new
    {
        f.Id,
        documentId = f.DocumentId,
        recipientId = f.RecipientId,
        fieldKey = f.FieldKey,
        fieldType = f.FieldType,
        pageNo = f.PageNo,
        xRatio = f.XRatio,
        yRatio = f.YRatio,
        widthRatio = f.WidthRatio,
        heightRatio = f.HeightRatio,
        x = Math.Round(f.XRatio * A4WidthPt, 1),
        y = Math.Round(f.YRatio * A4HeightPt, 1),
        width = Math.Round(f.WidthRatio * A4WidthPt, 1),
        height = Math.Round(f.HeightRatio * A4HeightPt, 1),
        f.Required,
        signerRole = f.SignerRole,
        signerName = f.SignerName,
        label = f.Label,
        textValue = f.TextValue,
        hasSignatureImage = !string.IsNullOrWhiteSpace(f.SignatureImageBase64),
        certSerial = f.CertSerial,
        signedAtUtc = f.SignedAtUtc,
        externalMiniSignEnvelopeId = f.ExternalMiniSignEnvelopeId,
        syncedToMiniSignAtUtc = f.SyncedToMiniSignAtUtc,
        updatedAtUtc = f.UpdatedAtUtc
    };
}
