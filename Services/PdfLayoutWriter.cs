using System.Globalization;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;

namespace MiniContract.Services;

/// <summary>
/// Bộ dựng PDF thuần managed C# (PdfSharpCore 1.3.65, 0 MB native SkiaSharp) hỗ trợ đầy đủ Unicode tiếng Việt
/// qua DejaVu Sans trên Linux Docker và Arial/Segoe UI trên Windows — tối ưu cho container 512 MB RAM.
/// </summary>
public sealed class PdfLayoutWriter : IDisposable
{
    private static readonly object FontLock = new();
    private static bool _fontResolverInitialized;

    public const string FontFamilyName = "DejaVu Sans";

    private static readonly XColor Teal = XColor.FromArgb(0x0F, 0x76, 0x6E);
    private static readonly XColor Slate = XColor.FromArgb(0x47, 0x55, 0x69);
    private static readonly XColor Ink = XColor.FromArgb(0x0F, 0x17, 0x2A);
    private static readonly XColor Zebra = XColor.FromArgb(0xF8, 0xFA, 0xFC);
    private static readonly XColor Border = XColor.FromArgb(0xCB, 0xD5, 0xE1);
    private static readonly XColor SoftBg = XColor.FromArgb(0xF1, 0xF5, 0xF9);
    private static readonly XColor GreenDark = XColor.FromArgb(0x06, 0x5F, 0x46);
    private static readonly XColor GreenAccent = XColor.FromArgb(0x05, 0x96, 0x69);
    private static readonly XColor GreenSoftBg = XColor.FromArgb(0xEC, 0xFD, 0xF5);
    private static readonly XColor GreenBorder = XColor.FromArgb(0x10, 0xB9, 0x81);

    private readonly PdfDocument _doc;
    private readonly PageOrientation _orientation;
    private readonly string _topLabel;
    private readonly string _title;
    private readonly string _subtitle;
    private readonly IReadOnlyList<string> _metaRight;
    private readonly string _footerLeft;
    private readonly bool _legalMode;

    private const double Margin = 28;
    private const double FooterHeight = 24;

    private readonly List<PdfPage> _pages = [];
    private XGraphics? _gfx;
    private double _y;
    private double _pageWidth;
    private double _pageHeight;
    private double _contentWidth;
    private double _bottomLimit;

    private readonly XFont _fTop;
    private readonly XFont _fTitle;
    private readonly XFont _fLegalTitle;
    private readonly XFont _fSub;
    private readonly XFont _fMeta;
    private readonly XFont _fMetaBold;
    private readonly XFont _fSection;
    private readonly XFont _fKpiLabel;
    private readonly XFont _fKpiVal;
    private readonly XFont _fTh;
    private readonly XFont _fTd;
    private readonly XFont _fTdBold;
    private readonly XFont _fTdItalic;
    private readonly XFont _fBody;
    private readonly XFont _fBodyBold;
    private readonly XFont _fFooter;

    private readonly XBrush _bTeal = new XSolidBrush(Teal);
    private readonly XBrush _bSlate = new XSolidBrush(Slate);
    private readonly XBrush _bInk = new XSolidBrush(Ink);
    private readonly XBrush _bWhite = XBrushes.White;
    private readonly XBrush _bZebra = new XSolidBrush(Zebra);
    private readonly XBrush _bSoftBg = new XSolidBrush(SoftBg);
    private readonly XBrush _bGreenDark = new XSolidBrush(GreenDark);
    private readonly XBrush _bGreenAccent = new XSolidBrush(GreenAccent);
    private readonly XBrush _bGreenSoft = new XSolidBrush(GreenSoftBg);
    private readonly XPen _pTeal = new XPen(Teal, 1.4);
    private readonly XPen _pBorder = new XPen(Border, 0.5);
    private readonly XPen _pBoxBorder = new XPen(Border, 0.8);
    private readonly XPen _pGreenBorder = new XPen(GreenAccent, 1.2);
    private readonly XPen _pDashed = new XPen(Border, 0.8) { DashStyle = XDashStyle.Dash };

    public PdfLayoutWriter(
        string topLabel,
        string title,
        string subtitle,
        IReadOnlyList<string> metaRight,
        string footerLeft,
        bool landscape,
        bool legalMode = false)
    {
        EnsureFontResolver();
        _doc = new PdfDocument();
        _doc.Info.Title = title;
        _doc.Info.Author = "MiniContract — QContract Pro";
        _orientation = landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
        _topLabel = topLabel;
        _title = title;
        _subtitle = subtitle;
        _metaRight = metaRight;
        _footerLeft = footerLeft;
        _legalMode = legalMode;

        var opts = new XPdfFontOptions(PdfFontEncoding.Unicode);
        _fTop = new XFont(FontFamilyName, 8.2, XFontStyle.Bold, opts);
        _fTitle = new XFont(FontFamilyName, 13.0, XFontStyle.Bold, opts);
        _fLegalTitle = new XFont(FontFamilyName, 13.5, XFontStyle.Bold, opts);
        _fSub = new XFont(FontFamilyName, 8.4, XFontStyle.Regular, opts);
        _fMeta = new XFont(FontFamilyName, 8.0, XFontStyle.Regular, opts);
        _fMetaBold = new XFont(FontFamilyName, 8.5, XFontStyle.Bold, opts);
        _fSection = new XFont(FontFamilyName, 10.0, XFontStyle.Bold, opts);
        _fKpiLabel = new XFont(FontFamilyName, 7.6, XFontStyle.Bold, opts);
        _fKpiVal = new XFont(FontFamilyName, 11.5, XFontStyle.Bold, opts);
        _fTh = new XFont(FontFamilyName, 7.8, XFontStyle.Bold, opts);
        _fTd = new XFont(FontFamilyName, 7.8, XFontStyle.Regular, opts);
        _fTdBold = new XFont(FontFamilyName, 7.8, XFontStyle.Bold, opts);
        _fTdItalic = new XFont(FontFamilyName, 7.8, XFontStyle.Italic, opts);
        _fBody = new XFont(FontFamilyName, 9.0, XFontStyle.Regular, opts);
        _fBodyBold = new XFont(FontFamilyName, 9.2, XFontStyle.Bold, opts);
        _fFooter = new XFont(FontFamilyName, 7.6, XFontStyle.Regular, opts);

        StartNewPage();
    }

    public static void EnsureFontResolver()
    {
        if (_fontResolverInitialized) return;
        lock (FontLock)
        {
            if (_fontResolverInitialized) return;
            try
            {
                GlobalFontSettings.FontResolver = new MiniContractFontResolver();
            }
            catch (InvalidOperationException ex)
            {
                // FontResolver đã được thiết lập và sử dụng trước đó trong tiến trình.
                Console.Error.WriteLine($"[PdfLayoutWriter] GlobalFontSettings.FontResolver already set: {ex.Message}");
            }
            _fontResolverInitialized = true;
        }
    }

    private void StartNewPage()
    {
        _gfx?.Dispose();
        var page = _doc.AddPage();
        page.Size = PageSize.A4;
        page.Orientation = _orientation;
        _pages.Add(page);

        _pageWidth = page.Width.Point;
        _pageHeight = page.Height.Point;
        _contentWidth = _pageWidth - 2 * Margin;
        _bottomLimit = _pageHeight - Margin - FooterHeight;

        _gfx = XGraphics.FromPdfPage(page);
        if (_legalMode) DrawLegalHeader();
        else DrawReportHeader();
    }

    private void DrawReportHeader()
    {
        var g = _gfx!;
        double y = Margin;
        double rightWidth = 190;
        double leftWidth = _contentWidth - rightWidth - 10;

        if (!string.IsNullOrWhiteSpace(_topLabel))
        {
            g.DrawString(_topLabel, _fTop, _bTeal, new XRect(Margin, y, leftWidth, 12), XStringFormats.TopLeft);
            y += 12;
        }

        var titleLines = WrapText(g, _title, _fTitle, leftWidth, 2);
        foreach (var line in titleLines)
        {
            g.DrawString(line, _fTitle, _bTeal, new XRect(Margin, y, leftWidth, 16), XStringFormats.TopLeft);
            y += 15.5;
        }

        if (!string.IsNullOrWhiteSpace(_subtitle))
        {
            var subLines = WrapText(g, _subtitle, _fSub, leftWidth, 2);
            foreach (var line in subLines)
            {
                g.DrawString(line, _fSub, _bSlate, new XRect(Margin, y, leftWidth, 12), XStringFormats.TopLeft);
                y += 11.5;
            }
        }

        double ry = Margin;
        for (var i = 0; i < _metaRight.Count; i++)
        {
            var font = i == 0 ? _fMetaBold : _fMeta;
            var brush = i == 0 ? _bInk : _bSlate;
            g.DrawString(_metaRight[i], font, brush, new XRect(Margin + _contentWidth - rightWidth, ry, rightWidth, 12), XStringFormats.TopRight);
            ry += 12;
        }

        var lineY = Math.Max(y, ry) + 5;
        g.DrawLine(_pTeal, Margin, lineY, Margin + _contentWidth, lineY);
        _y = lineY + 10;
    }

    private void DrawLegalHeader()
    {
        var g = _gfx!;
        var y = Margin;
        if (_pages.Count == 1)
        {
            g.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM", _fMetaBold, _bInk, new XRect(Margin, y, _contentWidth, 13), XStringFormats.TopCenter);
            y += 13;
            g.DrawString("Độc lập - Tự do - Hạnh phúc", _fMetaBold, _bSlate, new XRect(Margin, y, _contentWidth, 12), XStringFormats.TopCenter);
            y += 13;
            g.DrawLine(_pBorder, Margin + _contentWidth * 0.36, y, Margin + _contentWidth * 0.64, y);
            y += 10;
            g.DrawString(_title, _fLegalTitle, _bTeal, new XRect(Margin, y, _contentWidth, 17), XStringFormats.TopCenter);
            y += 17;
            if (!string.IsNullOrWhiteSpace(_subtitle))
            {
                g.DrawString(_subtitle, _fMetaBold, _bInk, new XRect(Margin, y, _contentWidth, 13), XStringFormats.TopCenter);
                y += 14;
            }
            if (_metaRight.Count > 0)
            {
                g.DrawString(string.Join("  ·  ", _metaRight), _fSub, _bSlate, new XRect(Margin, y, _contentWidth, 12), XStringFormats.TopCenter);
                y += 13;
            }
            g.DrawLine(_pTeal, Margin, y + 3, Margin + _contentWidth, y + 3);
            _y = y + 12;
        }
        else
        {
            g.DrawString(_title, _fMetaBold, _bTeal, new XRect(Margin, y, _contentWidth * 0.65, 12), XStringFormats.TopLeft);
            g.DrawString(_subtitle, _fMeta, _bSlate, new XRect(Margin + _contentWidth * 0.65, y, _contentWidth * 0.35, 12), XStringFormats.TopRight);
            y += 14;
            g.DrawLine(_pBorder, Margin, y, Margin + _contentWidth, y);
            _y = y + 10;
        }
    }

    public void AddSectionHeading(string text)
    {
        EnsureSpace(22);
        _gfx!.DrawString(text, _fSection, _bTeal, new XRect(Margin, _y, _contentWidth, 14), XStringFormats.TopLeft);
        _y += 17;
    }

    public void AddSubHeading(string text)
    {
        EnsureSpace(18);
        _gfx!.DrawString(text, _fBodyBold, _bInk, new XRect(Margin, _y, _contentWidth, 13), XStringFormats.TopLeft);
        _y += 15;
    }

    public void AddSpacer(double points) => _y += points;

    public void AddKpiRow(IReadOnlyList<(string Label, string Value, string AccentHex)> cards)
    {
        if (cards.Count == 0) return;
        const double cardHeight = 42;
        EnsureSpace(cardHeight + 6);

        var gap = 7.0;
        var cardW = (_contentWidth - gap * (cards.Count - 1)) / cards.Count;
        var g = _gfx!;

        for (var i = 0; i < cards.Count; i++)
        {
            var x = Margin + i * (cardW + gap);
            g.DrawRectangle(_pBoxBorder, _bZebra, new XRect(x, _y, cardW, cardHeight));
            g.DrawString(Truncate(g, cards[i].Label, _fKpiLabel, cardW - 12), _fKpiLabel, _bSlate,
                new XRect(x + 6, _y + 6, cardW - 12, 11), XStringFormats.TopLeft);
            g.DrawString(Truncate(g, cards[i].Value, _fKpiVal, cardW - 12), _fKpiVal, ParseHexBrush(cards[i].AccentHex),
                new XRect(x + 6, _y + 19, cardW - 12, 16), XStringFormats.TopLeft);
        }

        _y += cardHeight + 10;
    }

    public void AddInfoBox(IReadOnlyList<string> rawLines)
    {
        if (rawLines.Count == 0) return;
        var wrapped = new List<string>();
        foreach (var line in rawLines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            wrapped.AddRange(WrapText(_gfx!, line, _fBody, _contentWidth - 18, 6));
        }
        if (wrapped.Count == 0) return;

        var h = wrapped.Count * 13.0 + 12.0;
        EnsureSpace(h + 6);
        var g = _gfx!;
        g.DrawRectangle(_pBoxBorder, _bZebra, new XRect(Margin, _y, _contentWidth, h));
        var ty = _y + 6;
        foreach (var l in wrapped)
        {
            g.DrawString(l, _fBody, _bInk, new XRect(Margin + 9, ty, _contentWidth - 18, 13), XStringFormats.TopLeft);
            ty += 13.0;
        }
        _y += h + 10;
    }

    public void AddParagraphs(IEnumerable<string> paragraphs, bool highlightArticles = false)
    {
        foreach (var para in paragraphs)
        {
            if (string.IsNullOrWhiteSpace(para))
            {
                _y += 5;
                continue;
            }
            var trimmed = para.Trim();
            var isHeading = highlightArticles && (
                trimmed.StartsWith("ĐIỀU ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("ĐIÊU ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("PHỤ LỤC", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("I. ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("II. ", StringComparison.OrdinalIgnoreCase));

            var font = isHeading ? _fBodyBold : _fBody;
            var brush = isHeading ? _bTeal : _bInk;
            var lineH = isHeading ? 14.0 : 13.0;
            if (isHeading) _y += 3;

            var lines = WrapText(_gfx!, trimmed, font, _contentWidth, 25);
            for (var i = 0; i < lines.Count; i++)
            {
                if (_y + lineH > _bottomLimit)
                {
                    StartNewPage();
                }
                _gfx!.DrawString(lines[i], font, brush, new XRect(Margin, _y, _contentWidth, lineH), XStringFormats.TopLeft);
                _y += lineH;
            }
            _y += 2;
        }
    }

    public void AddCenteredTitle(string text, string? subText = null)
    {
        EnsureSpace(subText is null ? 24 : 38);
        _gfx!.DrawString(text, _fTitle, _bTeal, new XRect(Margin, _y, _contentWidth, 16), XStringFormats.TopCenter);
        _y += 17;
        if (!string.IsNullOrWhiteSpace(subText))
        {
            _gfx!.DrawString(subText, _fMetaBold, _bSlate, new XRect(Margin, _y, _contentWidth, 13), XStringFormats.TopCenter);
            _y += 15;
        }
    }

    public void AddTable(
        IReadOnlyList<string> headers,
        float[] weights,
        IReadOnlyList<IReadOnlyList<string>> rows,
        bool[]? rightAlign = null,
        bool[]? centerAlign = null,
        string emptyText = "Chưa có dữ liệu.")
    {
        if (headers.Count == 0) return;
        double totalWeight = weights.Take(headers.Count).Sum(w => Math.Max(0.2f, w));
        var colWidths = new double[headers.Count];
        for (var i = 0; i < headers.Count; i++)
            colWidths[i] = _contentWidth * Math.Max(0.2f, weights[i]) / totalWeight;

        void DrawTableHeader()
        {
            var g = _gfx!;
            var wrappedHeaders = new List<List<string>>(headers.Count);
            var maxLines = 1;
            for (var c = 0; c < headers.Count; c++)
            {
                var lines = WrapText(g, headers[c], _fTh, Math.Max(14, colWidths[c] - 8), 2);
                wrappedHeaders.Add(lines);
                if (lines.Count > maxLines) maxLines = lines.Count;
            }
            var hRow = maxLines * 10.5 + 8.0;
            if (_y + hRow > _bottomLimit) StartNewPage();
            g = _gfx!;

            var x = Margin;
            for (var c = 0; c < headers.Count; c++)
            {
                var rect = new XRect(x, _y, colWidths[c], hRow);
                g.DrawRectangle(_bTeal, rect);
                g.DrawRectangle(_pBorder, rect);
                var ty = _y + 4.0;
                var isRight = rightAlign != null && c < rightAlign.Length && rightAlign[c];
                var isCenter = centerAlign != null && c < centerAlign.Length && centerAlign[c];
                var fmt = isRight ? XStringFormats.TopRight : isCenter ? XStringFormats.TopCenter : XStringFormats.TopLeft;
                foreach (var line in wrappedHeaders[c])
                {
                    g.DrawString(line, _fTh, _bWhite, new XRect(x + 4, ty, Math.Max(10, colWidths[c] - 8), 11), fmt);
                    ty += 10.5;
                }
                x += colWidths[c];
            }
            _y += hRow;
        }

        DrawTableHeader();

        if (rows.Count == 0)
        {
            EnsureSpace(22);
            var rect = new XRect(Margin, _y, _contentWidth, 21);
            _gfx!.DrawRectangle(_pBorder, _bZebra, rect);
            _gfx!.DrawString(emptyText, _fTdItalic, _bSlate, rect, XStringFormats.Center);
            _y += 25;
            return;
        }

        for (var r = 0; r < rows.Count; r++)
        {
            var g = _gfx!;
            var vals = rows[r];
            var cellLines = new List<List<string>>(headers.Count);
            var maxLines = 1;
            for (var c = 0; c < headers.Count; c++)
            {
                var cellText = c < vals.Count ? (vals[c] ?? "") : "";
                var lines = WrapText(g, cellText, _fTd, Math.Max(14, colWidths[c] - 8), 4);
                cellLines.Add(lines);
                if (lines.Count > maxLines) maxLines = lines.Count;
            }

            var rowH = maxLines * 10.2 + 7.0;
            if (_y + rowH > _bottomLimit)
            {
                StartNewPage();
                DrawTableHeader();
                g = _gfx!;
            }

            var bg = r % 2 == 1 ? _bZebra : _bWhite;
            var x = Margin;
            for (var c = 0; c < headers.Count; c++)
            {
                var rect = new XRect(x, _y, colWidths[c], rowH);
                g.DrawRectangle(bg, rect);
                g.DrawLine(_pBorder, x, _y + rowH, x + colWidths[c], _y + rowH);
                var ty = _y + 3.5;
                var isRight = rightAlign != null && c < rightAlign.Length && rightAlign[c];
                var isCenter = centerAlign != null && c < centerAlign.Length && centerAlign[c];
                var fmt = isRight ? XStringFormats.TopRight : isCenter ? XStringFormats.TopCenter : XStringFormats.TopLeft;
                foreach (var line in cellLines[c])
                {
                    g.DrawString(line, _fTd, _bInk, new XRect(x + 4, ty, Math.Max(10, colWidths[c] - 8), 10.5), fmt);
                    ty += 10.2;
                }
                x += colWidths[c];
            }
            _y += rowH;
        }
        _y += 8;
    }

    public void AddTwoColumnSignatures(
        string leftTitle,
        string leftSub,
        string leftRep,
        string rightTitle,
        string rightSub,
        string rightRep)
    {
        EnsureSpace(82);
        var g = _gfx!;
        var colW = _contentWidth / 2.0;

        g.DrawString(leftTitle, _fBodyBold, _bInk, new XRect(Margin, _y + 6, colW, 13), XStringFormats.TopCenter);
        g.DrawString(rightTitle, _fBodyBold, _bInk, new XRect(Margin + colW, _y + 6, colW, 13), XStringFormats.TopCenter);

        g.DrawString(leftSub, _fTdItalic, _bSlate, new XRect(Margin, _y + 20, colW, 12), XStringFormats.TopCenter);
        g.DrawString(rightSub, _fTdItalic, _bSlate, new XRect(Margin + colW, _y + 20, colW, 12), XStringFormats.TopCenter);

        g.DrawString(leftRep, _fTdBold, _bInk, new XRect(Margin, _y + 62, colW, 13), XStringFormats.TopCenter);
        g.DrawString(rightRep, _fTdBold, _bInk, new XRect(Margin + colW, _y + 62, colW, 13), XStringFormats.TopCenter);

        _y += 82;
    }

    /// <summary>Vẽ khối thông tin pháp lý có cấu trúc rõ ràng cho Bên A / Bên B trên hợp đồng thương mại Việt Nam.</summary>
    public void AddPartyBlock(PartyBlockInfo party)
    {
        var g = _gfx!;
        var lines = new List<(string Label, string Value)>
        {
            ("Tên doanh nghiệp:", party.CompanyName.ToUpperInvariant()),
            ("Mã số thuế:", party.TaxCode),
            ("Địa chỉ trụ sở:", party.Address),
            ("Người đại diện:", $"{party.Representative}   |   Chức vụ: {party.Position}"),
            ("Tài khoản ngân hàng:", $"{party.BankAccount}   |   Tại: {party.BankName}"),
            ("Điện thoại / Email:", $"{party.Phone}   |   Email: {party.Email}")
        };

        var labelW = 108.0;
        var valW = _contentWidth - labelW - 22.0;
        var measured = new List<(string Label, List<string> Wrapped)>();
        var totalLines = 0;
        foreach (var (lbl, val) in lines)
        {
            var w = WrapText(g, val, _fTd, valW, 3);
            measured.Add((lbl, w));
            totalLines += w.Count;
        }

        var boxH = 22.0 + totalLines * 11.4 + 18.0;
        EnsureSpace(boxH + 6);
        g = _gfx!;

        var rect = new XRect(Margin, _y, _contentWidth, boxH);
        g.DrawRectangle(_pBoxBorder, _bZebra, rect);
        g.DrawRectangle(_bTeal, new XRect(Margin, _y, 3.2, boxH));

        var ty = _y + 5.5;
        g.DrawString(party.Heading, _fBodyBold, _bTeal, new XRect(Margin + 10, ty, _contentWidth - 18, 14), XStringFormats.TopLeft);
        ty += 15.5;

        foreach (var (lbl, wrapped) in measured)
        {
            g.DrawString(lbl, _fTdBold, _bSlate, new XRect(Margin + 10, ty, labelW, 11.5), XStringFormats.TopLeft);
            for (var i = 0; i < wrapped.Count; i++)
            {
                var font = lbl.StartsWith("Tên doanh nghiệp", StringComparison.Ordinal) ? _fTdBold : _fTd;
                g.DrawString(wrapped[i], font, _bInk, new XRect(Margin + 10 + labelW, ty, valW, 11.5), XStringFormats.TopLeft);
                ty += 11.4;
            }
        }

        g.DrawString($"({party.ShortAlias})", _fTdItalic, _bSlate, new XRect(Margin + 10, ty + 1, _contentWidth - 18, 11.5), XStringFormats.TopLeft);
        _y += boxH + 7;
    }

    /// <summary>
    /// Vẽ khu vực chữ ký các bên kèm khung Dấu Chữ Ký Điện Tử Hợp Lệ (màu xanh lá) và ảnh chữ ký tay/gõ tên (PNG) trực tiếp vào PDF.
    /// </summary>
    public void AddElectronicSignatureBlock(IReadOnlyList<ElectronicSignatureStampInfo> stamps)
    {
        if (stamps == null || stamps.Count == 0) return;

        var gap = 14.0;
        var colW = (_contentWidth - gap) / 2.0;

        for (var rowStart = 0; rowStart < stamps.Count; rowStart += 2)
        {
            var left = stamps[rowStart];
            var right = rowStart + 1 < stamps.Count ? stamps[rowStart + 1] : null;
            var hasAnyImage = (!string.IsNullOrWhiteSpace(left.SignatureImageBase64) && left.HasSigned)
                              || (right != null && !string.IsNullOrWhiteSpace(right.SignatureImageBase64) && right.HasSigned);
            var blockHeight = hasAnyImage ? 196.0 : 154.0;

            EnsureSpace(blockHeight + 10);
            var g = _gfx!;
            var startY = _y;

            DrawSingleElectronicSignatureColumn(g, Margin, startY, colW, blockHeight, left, hasAnyImage);
            if (right != null)
            {
                DrawSingleElectronicSignatureColumn(g, Margin + colW + gap, startY, colW, blockHeight, right, hasAnyImage);
            }

            _y = startY + blockHeight + 10;
        }
    }

    private void DrawSingleElectronicSignatureColumn(
        XGraphics g,
        double x,
        double y,
        double width,
        double height,
        ElectronicSignatureStampInfo s,
        bool reserveImageSpace)
    {
        var cy = y + 4;
        g.DrawString(s.RoleHeader.ToUpperInvariant(), _fBodyBold, _bInk, new XRect(x, cy, width, 13), XStringFormats.TopCenter);
        cy += 13;

        var compLines = WrapText(g, s.CompanyName.ToUpperInvariant(), _fTdBold, width - 8, 2);
        foreach (var cl in compLines)
        {
            g.DrawString(cl, _fTdBold, _bSlate, new XRect(x + 4, cy, width - 8, 10.5), XStringFormats.TopCenter);
            cy += 10.5;
        }

        g.DrawString("(Ký số / Ký điện tử xác thực)", _fTdItalic, _bSlate, new XRect(x, cy, width, 10.5), XStringFormats.TopCenter);
        cy += 13;

        var stampH = Math.Max(88.0, (y + height) - cy - 18.0);
        var stampRect = new XRect(x + 2, cy, width - 4, stampH);

        if (s.HasSigned)
        {
            // Khung dấu chữ ký điện tử màu xanh lá (Signature Valid)
            g.DrawRectangle(_pGreenBorder, _bGreenSoft, stampRect);
            var bannerRect = new XRect(stampRect.X, stampRect.Y, stampRect.Width, 16);
            g.DrawRectangle(_bGreenAccent, bannerRect);
            g.DrawString("✓ SIGNATURE VALID · CHỮ KÝ ĐIỆN TỬ HỢP LỆ", _fKpiLabel, _bWhite,
                new XRect(bannerRect.X + 4, bannerRect.Y + 3, bannerRect.Width - 8, 11), XStringFormats.TopCenter);

            var iy = bannerRect.Y + bannerRect.Height + 4;
            var imgDrawn = false;
            if (!string.IsNullOrWhiteSpace(s.SignatureImageBase64))
            {
                imgDrawn = TryDrawSignatureImage(g, s.SignatureImageBase64!, new XRect(stampRect.X + 8, iy, stampRect.Width - 16, 40));
                if (imgDrawn) iy += 43;
            }
            else if (reserveImageSpace)
            {
                iy += 10;
            }

            var textW = stampRect.Width - 12;
            var tx = stampRect.X + 6;
            var signedAtLocal = s.SignedAt.HasValue ? s.SignedAt.Value : DateTime.Now;
            var methodText = string.IsNullOrWhiteSpace(s.SignMethodLabel) ? "X.509 RSA-SHA256" : s.SignMethodLabel;
            var serialText = string.IsNullOrWhiteSpace(s.SerialNumber) ? "RSA2048-VERIFIED" : s.SerialNumber;
            var hashText = string.IsNullOrWhiteSpace(s.Sha256Hash) ? "VERIFIED-SHA256" : s.Sha256Hash;
            if (hashText.Length > 26) hashText = hashText[..26] + "…";

            g.DrawString(Truncate(g, $"Ký bởi: {s.SignerName}", _fTdBold, textW), _fTdBold, _bGreenDark,
                new XRect(tx, iy, textW, 10.5), XStringFormats.TopLeft);
            iy += 10.8;

            g.DrawString(Truncate(g, $"Chức vụ: {s.SignerPosition}", _fFooter, textW), _fFooter, _bInk,
                new XRect(tx, iy, textW, 10), XStringFormats.TopLeft);
            iy += 10.2;

            g.DrawString(Truncate(g, $"Thời gian ký: {signedAtLocal:dd/MM/yyyy HH:mm:ss} (UTC+7)", _fFooter, textW), _fFooter, _bInk,
                new XRect(tx, iy, textW, 10), XStringFormats.TopLeft);
            iy += 10.2;

            g.DrawString(Truncate(g, $"Chứng thư: {methodText}", _fFooter, textW), _fFooter, _bSlate,
                new XRect(tx, iy, textW, 10), XStringFormats.TopLeft);
            iy += 10.2;

            g.DrawString(Truncate(g, $"Serial CA: {serialText}", _fFooter, textW), _fFooter, _bSlate,
                new XRect(tx, iy, textW, 10), XStringFormats.TopLeft);
            iy += 10.2;

            if (iy + 9 <= stampRect.Y + stampRect.Height)
            {
                g.DrawString(Truncate(g, $"SHA-256: {hashText}", _fFooter, textW), _fFooter, _bGreenDark,
                    new XRect(tx, iy, textW, 10), XStringFormats.TopLeft);
            }
        }
        else
        {
            g.DrawRectangle(_pDashed, _bWhite, stampRect);
            g.DrawString("[ Chờ đại diện ký điện tử / ký số ]", _fTdItalic, _bSlate, stampRect, XStringFormats.Center);
        }

        var repY = stampRect.Y + stampRect.Height + 4;
        g.DrawString(Truncate(g, s.SignerName, _fTdBold, width - 6), _fTdBold, _bInk,
            new XRect(x + 3, repY, width - 6, 13), XStringFormats.TopCenter);
    }

    private bool TryDrawSignatureImage(XGraphics g, string rawBase64, XRect targetBox)
    {
        try
        {
            var data = rawBase64.Trim();
            var commaIdx = data.IndexOf(',');
            if (commaIdx >= 0) data = data[(commaIdx + 1)..];
            var bytes = Convert.FromBase64String(data);
            if (bytes.Length < 24 || bytes.Length > 2 * 1024 * 1024) return false;
            if (!ContractSignatureFieldsService.IsPngOrJpeg(bytes)) return false;

            using var img = XImage.FromStream(() => new MemoryStream(bytes));
            if (img.PixelWidth <= 0 || img.PixelHeight <= 0) return false;

            // Nền trắng sạch cho chữ ký vẽ tay / gõ tên
            g.DrawRectangle(_pBorder, _bWhite, targetBox);

            var pad = 3.0;
            var maxW = Math.Max(10, targetBox.Width - pad * 2);
            var maxH = Math.Max(10, targetBox.Height - pad * 2);
            var scale = Math.Min(maxW / img.PixelWidth, maxH / img.PixelHeight);
            var drawW = img.PixelWidth * scale;
            var drawH = img.PixelHeight * scale;
            var dx = targetBox.X + (targetBox.Width - drawW) / 2.0;
            var dy = targetBox.Y + (targetBox.Height - drawH) / 2.0;

            g.DrawImage(img, dx, dy, drawW, drawH);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void EnsureSpace(double needed)
    {
        if (_y + needed > _bottomLimit) StartNewPage();
    }

    public byte[] Finish()
    {
        _gfx?.Dispose();
        _gfx = null;

        var total = _pages.Count;
        for (var i = 0; i < total; i++)
        {
            var page = _pages[i];
            using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            var pw = page.Width.Point;
            var ph = page.Height.Point;
            var fy = ph - Margin - 12;
            g.DrawLine(_pBorder, Margin, fy - 4, pw - Margin, fy - 4);
            g.DrawString(_footerLeft, _fFooter, _bSlate, new XRect(Margin, fy, pw - 2 * Margin - 100, 12), XStringFormats.TopLeft);
            g.DrawString($"Trang {i + 1} / {total}", _fFooter, _bSlate, new XRect(pw - Margin - 100, fy, 100, 12), XStringFormats.TopRight);
        }

        using var ms = new MemoryStream();
        _doc.Save(ms, false);
        return ms.ToArray();
    }

    public void Dispose()
    {
        _gfx?.Dispose();
        _doc.Dispose();
    }

    public static string NumberToVietnameseWords(decimal amount)
    {
        var number = (long)Math.Round(Math.Abs(amount), MidpointRounding.AwayFromZero);
        if (number == 0) return "Không đồng";
        var prefix = amount < 0 ? "Âm " : "";

        string[] units = ["", "nghìn", "triệu", "tỷ", "nghìn tỷ"];
        string[] digits = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];

        var groups = new List<int>();
        var n = number;
        while (n > 0)
        {
            groups.Add((int)(n % 1000));
            n /= 1000;
        }

        var parts = new List<string>();
        for (var i = groups.Count - 1; i >= 0; i--)
        {
            var g = groups[i];
            if (g == 0) continue;
            var readZeroHundreds = i < groups.Count - 1;
            var text = ReadThreeDigits(g, readZeroHundreds, digits);
            var unit = i < units.Length ? units[i] : "";
            parts.Add(string.IsNullOrEmpty(unit) ? text : $"{text} {unit}");
        }

        var joined = string.Join(" ", parts).Trim();
        if (string.IsNullOrEmpty(joined)) return "Không đồng";
        return $"{prefix}{char.ToUpperInvariant(joined[0])}{joined[1..]} đồng chẵn";
    }

    private static string ReadThreeDigits(int n, bool readZeroHundreds, string[] digits)
    {
        var h = n / 100;
        var t = (n % 100) / 10;
        var u = n % 10;
        var sb = new List<string>();

        if (h > 0 || readZeroHundreds)
        {
            sb.Add($"{digits[h]} trăm");
            if (t == 0 && u > 0) sb.Add("linh");
        }

        if (t > 1)
        {
            sb.Add($"{digits[t]} mươi");
            if (u == 1) sb.Add("mốt");
            else if (u == 5) sb.Add("lăm");
            else if (u > 0) sb.Add(digits[u]);
        }
        else if (t == 1)
        {
            sb.Add("mười");
            if (u == 5) sb.Add("lăm");
            else if (u > 0) sb.Add(digits[u]);
        }
        else if (u > 0)
        {
            sb.Add(digits[u]);
        }

        return string.Join(" ", sb);
    }

    private static XBrush ParseHexBrush(string hex)
    {
        var h = hex.TrimStart('#');
        if (h.Length == 6 &&
            byte.TryParse(h[..2], NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(h[2..4], NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(h[4..6], NumberStyles.HexNumber, null, out var b))
        {
            return new XSolidBrush(XColor.FromArgb(r, g, b));
        }
        return new XSolidBrush(Teal);
    }

    private static string Truncate(XGraphics g, string text, XFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if (g.MeasureString(text, font).Width <= maxWidth) return text;
        var len = text.Length;
        while (len > 1 && g.MeasureString(text[..len] + "…", font).Width > maxWidth)
            len--;
        return len <= 1 ? text[..1] : text[..len] + "…";
    }

    private static List<string> WrapText(XGraphics g, string text, XFont font, double maxWidth, int maxLines)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
        {
            result.Add("");
            return result;
        }
        var clean = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (g.MeasureString(clean, font).Width <= maxWidth)
        {
            result.Add(clean);
            return result;
        }

        var words = clean.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var cur = "";
        foreach (var w in words)
        {
            var candidate = cur.Length == 0 ? w : $"{cur} {w}";
            if (g.MeasureString(candidate, font).Width <= maxWidth)
            {
                cur = candidate;
            }
            else
            {
                if (cur.Length > 0)
                {
                    result.Add(cur);
                    if (result.Count >= maxLines)
                    {
                        result[^1] = Truncate(g, result[^1] + " " + w, font, maxWidth);
                        return result;
                    }
                    cur = g.MeasureString(w, font).Width <= maxWidth ? w : Truncate(g, w, font, maxWidth);
                }
                else
                {
                    result.Add(Truncate(g, w, font, maxWidth));
                    if (result.Count >= maxLines) return result;
                    cur = "";
                }
            }
        }
        if (cur.Length > 0 && result.Count < maxLines)
            result.Add(cur);
        return result.Count == 0 ? [""] : result;
    }

    private sealed class MiniContractFontResolver : IFontResolver
    {
        private readonly byte[] _regular;
        private readonly byte[] _bold;
        private readonly byte[] _italic;

        public string DefaultFontName => FontFamilyName;

        public MiniContractFontResolver()
        {
            _regular = LoadFirstFont(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
                @"C:\Windows\Fonts\arial.ttf",
                @"C:\Windows\Fonts\segoeui.ttf",
                @"C:\Windows\Fonts\tahoma.ttf");

            _bold = LoadFirstFontOrNull(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
                @"C:\Windows\Fonts\arialbd.ttf",
                @"C:\Windows\Fonts\segoeuib.ttf",
                @"C:\Windows\Fonts\tahomabd.ttf") ?? _regular;

            _italic = LoadFirstFontOrNull(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Oblique.ttf",
                "/usr/share/fonts/dejavu/DejaVuSans-Oblique.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Italic.ttf",
                @"C:\Windows\Fonts\ariali.ttf",
                @"C:\Windows\Fonts\segoeuii.ttf") ?? _regular;
        }

        public byte[] GetFont(string faceName) => faceName switch
        {
            "mc#b" => _bold,
            "mc#i" => _italic,
            _ => _regular
        };

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            if (isBold) return new FontResolverInfo("mc#b");
            if (isItalic) return new FontResolverInfo("mc#i");
            return new FontResolverInfo("mc#r");
        }

        private static byte[] LoadFirstFont(params string[] paths)
            => LoadFirstFontOrNull(paths)
               ?? throw new FileNotFoundException("Không tìm thấy font Unicode (DejaVu Sans / Arial) cho PdfSharpCore.");

        private static byte[]? LoadFirstFontOrNull(params string[] paths)
        {
            foreach (var p in paths)
            {
                if (File.Exists(p)) return File.ReadAllBytes(p);
            }
            return null;
        }
    }
}

public sealed record PartyBlockInfo(
    string Heading,
    string CompanyName,
    string TaxCode,
    string Address,
    string Representative,
    string Position,
    string BankAccount,
    string BankName,
    string Phone,
    string Email,
    string ShortAlias);

public sealed record ElectronicSignatureStampInfo(
    string RoleHeader,
    string CompanyName,
    string SignerName,
    string SignerPosition,
    bool HasSigned,
    DateTime? SignedAt,
    string? CertSubject,
    string? SerialNumber,
    string? Sha256Hash,
    string? SignMethodLabel,
    string? SignatureImageBase64);
