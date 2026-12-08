using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace MiniContract.Services;

/// <summary>
/// Bộ dựng tài liệu Word (.docx) chuẩn OOXML thuần managed C# (ZipArchive + XDocument),
/// hỗ trợ đầy đủ Unicode tiếng Việt, bảng biểu viền chuẩn, căn giữa quốc hiệu và khối chữ ký.
/// </summary>
public sealed class DocxDocumentBuilder
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private readonly List<XElement> _bodyElements = [];

    public void AddCenteredLine(string text, bool bold = false, bool italic = false, int fontSizeHalfPt = 24, string? colorHex = null, int spaceAfter = 60)
    {
        _bodyElements.Add(BuildParagraph(text, bold, italic, fontSizeHalfPt, colorHex, "center", spaceAfter));
    }

    public void AddParagraph(string text, bool bold = false, bool italic = false, int fontSizeHalfPt = 22, string? colorHex = null, int spaceAfter = 100)
    {
        _bodyElements.Add(BuildParagraph(text, bold, italic, fontSizeHalfPt, colorHex, "both", spaceAfter));
    }

    public void AddHeading(string text, string colorHex = "0F766E")
    {
        _bodyElements.Add(BuildParagraph(text, bold: true, italic: false, fontSizeHalfPt: 23, colorHex: colorHex, align: "left", spaceAfter: 80, spaceBefore: 140));
    }

    public void AddSpacer(int spaceAfter = 120)
    {
        _bodyElements.Add(BuildParagraph("", false, false, 20, null, "left", spaceAfter));
    }

    public void AddTable(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows, bool[]? rightAlign = null)
    {
        var tbl = new XElement(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblW", new XAttribute(W + "w", "5000"), new XAttribute(W + "type", "pct")),
                new XElement(W + "tblBorders",
                    new XElement(W + "top", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "6"), new XAttribute(W + "color", "CBD5E1")),
                    new XElement(W + "left", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "6"), new XAttribute(W + "color", "CBD5E1")),
                    new XElement(W + "bottom", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "6"), new XAttribute(W + "color", "CBD5E1")),
                    new XElement(W + "right", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "6"), new XAttribute(W + "color", "CBD5E1")),
                    new XElement(W + "insideH", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "E2E8F0")),
                    new XElement(W + "insideV", new XAttribute(W + "val", "single"), new XAttribute(W + "sz", "4"), new XAttribute(W + "color", "E2E8F0")))));

        // Header row
        var hdrRow = new XElement(W + "tr");
        for (var c = 0; c < headers.Count; c++)
        {
            var align = rightAlign != null && c < rightAlign.Length && rightAlign[c] ? "right" : "left";
            hdrRow.Add(new XElement(W + "tc",
                new XElement(W + "tcPr",
                    new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "fill", "0F766E"))),
                BuildParagraph(headers[c], bold: true, italic: false, fontSizeHalfPt: 20, colorHex: "FFFFFF", align: align, spaceAfter: 40)));
        }
        tbl.Add(hdrRow);

        for (var r = 0; r < rows.Count; r++)
        {
            var tr = new XElement(W + "tr");
            var row = rows[r];
            var fill = r % 2 == 1 ? "F8FAFC" : "FFFFFF";
            for (var c = 0; c < headers.Count; c++)
            {
                var val = c < row.Count ? row[c] : "";
                var align = rightAlign != null && c < rightAlign.Length && rightAlign[c] ? "right" : "left";
                tr.Add(new XElement(W + "tc",
                    new XElement(W + "tcPr",
                        new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "fill", fill))),
                    BuildParagraph(val, bold: false, italic: false, fontSizeHalfPt: 20, colorHex: "0F172A", align: align, spaceAfter: 40)));
            }
            tbl.Add(tr);
        }

        _bodyElements.Add(tbl);
    }

    public void AddTwoColumnSignatures(string leftTitle, string leftSub, string leftRep, string rightTitle, string rightSub, string rightRep)
    {
        var tbl = new XElement(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblW", new XAttribute(W + "w", "5000"), new XAttribute(W + "type", "pct")),
                new XElement(W + "tblBorders",
                    new XElement(W + "top", new XAttribute(W + "val", "none")),
                    new XElement(W + "left", new XAttribute(W + "val", "none")),
                    new XElement(W + "bottom", new XAttribute(W + "val", "none")),
                    new XElement(W + "right", new XAttribute(W + "val", "none")),
                    new XElement(W + "insideH", new XAttribute(W + "val", "none")),
                    new XElement(W + "insideV", new XAttribute(W + "val", "none")))),
            new XElement(W + "tr",
                new XElement(W + "tc",
                    BuildParagraph(leftTitle, bold: true, italic: false, fontSizeHalfPt: 22, colorHex: "0F172A", align: "center", spaceAfter: 40),
                    BuildParagraph(leftSub, bold: false, italic: true, fontSizeHalfPt: 20, colorHex: "475569", align: "center", spaceAfter: 420),
                    BuildParagraph(leftRep, bold: true, italic: false, fontSizeHalfPt: 22, colorHex: "0F172A", align: "center", spaceAfter: 40)),
                new XElement(W + "tc",
                    BuildParagraph(rightTitle, bold: true, italic: false, fontSizeHalfPt: 22, colorHex: "0F172A", align: "center", spaceAfter: 40),
                    BuildParagraph(rightSub, bold: false, italic: true, fontSizeHalfPt: 20, colorHex: "475569", align: "center", spaceAfter: 420),
                    BuildParagraph(rightRep, bold: true, italic: false, fontSizeHalfPt: 22, colorHex: "0F172A", align: "center", spaceAfter: 40))));

        _bodyElements.Add(tbl);
    }

    public byte[] Build()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXml(zip, "[Content_Types].xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
                  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
                </Types>
                """);

            WriteXml(zip, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
                </Relationships>
                """);

            WriteXml(zip, "word/_rels/document.xml.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                </Relationships>
                """);

            WriteXml(zip, "word/styles.xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:docDefaults>
                    <w:rPrDefault>
                      <w:rPr>
                        <w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman"/>
                        <w:sz w:val="22"/>
                        <w:szCs w:val="22"/>
                      </w:rPr>
                    </w:rPrDefault>
                  </w:docDefaults>
                </w:styles>
                """);

            var body = new XElement(W + "body",
                _bodyElements,
                new XElement(W + "sectPr",
                    new XElement(W + "pgSz", new XAttribute(W + "w", "11906"), new XAttribute(W + "h", "16838")),
                    new XElement(W + "pgMar",
                        new XAttribute(W + "top", "1134"),
                        new XAttribute(W + "right", "1134"),
                        new XAttribute(W + "bottom", "1134"),
                        new XAttribute(W + "left", "1417"))));

            var doc = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W.NamespaceName), body));

            var entry = zip.CreateEntry("word/document.xml", CompressionLevel.Optimal);
            using var es = entry.Open();
            doc.Save(es);
        }
        return ms.ToArray();
    }

    private static XElement BuildParagraph(string text, bool bold, bool italic, int fontSizeHalfPt, string? colorHex, string align, int spaceAfter, int spaceBefore = 0)
    {
        var pPr = new XElement(W + "pPr",
            new XElement(W + "spacing",
                new XAttribute(W + "before", spaceBefore.ToString()),
                new XAttribute(W + "after", spaceAfter.ToString()),
                new XAttribute(W + "line", "276"),
                new XAttribute(W + "lineRule", "auto")),
            new XElement(W + "jc", new XAttribute(W + "val", align)));

        var rPr = new XElement(W + "rPr",
            new XElement(W + "rFonts", new XAttribute(W + "ascii", "Times New Roman"), new XAttribute(W + "hAnsi", "Times New Roman"), new XAttribute(W + "cs", "Times New Roman")),
            new XElement(W + "sz", new XAttribute(W + "val", fontSizeHalfPt.ToString())),
            new XElement(W + "szCs", new XAttribute(W + "val", fontSizeHalfPt.ToString())));

        if (bold) rPr.Add(new XElement(W + "b"));
        if (italic) rPr.Add(new XElement(W + "i"));
        if (!string.IsNullOrWhiteSpace(colorHex))
            rPr.Add(new XElement(W + "color", new XAttribute(W + "val", colorHex.TrimStart('#'))));

        var tEl = new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text ?? "");
        var r = new XElement(W + "r", rPr, tEl);

        return new XElement(W + "p", pPr, r);
    }

    private static void WriteXml(ZipArchive zip, string path, string xml)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var sw = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        sw.Write(xml.TrimStart());
    }
}
