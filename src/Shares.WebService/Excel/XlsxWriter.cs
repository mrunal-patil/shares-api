using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Shares.WebService.Excel;

/// <summary>
/// Writes an <see cref="ExcelTable"/> as a single-sheet .xlsx workbook.
/// An .xlsx file is a zip of a few XML parts; this writes the minimum Excel needs,
/// with a bold, frozen header row and dates formatted as yyyy-mm-dd.
/// </summary>
public static class XlsxWriter
{
    private const string MainNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelationshipsNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    // Indexes into cellXfs in styles.xml
    private const int HeaderStyle = 1;
    private const int DateStyle = 2;

    public static void Write(ExcelTable table, Stream output, string sheetName = "Sheet1")
    {
        using var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);

        WritePart(zip, "[Content_Types].xml", ContentTypes);
        WritePart(zip, "_rels/.rels", RootRelationships);
        WritePart(zip, "xl/workbook.xml", Workbook(sheetName));
        WritePart(zip, "xl/_rels/workbook.xml.rels", WorkbookRelationships);
        WritePart(zip, "xl/styles.xml", Styles);

        var sheetEntry = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest);
        using var sheetStream = sheetEntry.Open();
        WriteSheet(table, sheetStream);
    }

    private static void WriteSheet(ExcelTable table, Stream stream)
    {
        using var xml = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });

        xml.WriteStartDocument(true);
        xml.WriteStartElement("worksheet", MainNamespace);

        if (table.Headers.Count > 0)
        {
            // Keep the header row visible while scrolling
            xml.WriteStartElement("sheetViews", MainNamespace);
            xml.WriteStartElement("sheetView", MainNamespace);
            xml.WriteAttributeString("workbookViewId", "0");
            xml.WriteStartElement("pane", MainNamespace);
            xml.WriteAttributeString("ySplit", "1");
            xml.WriteAttributeString("topLeftCell", "A2");
            xml.WriteAttributeString("activePane", "bottomLeft");
            xml.WriteAttributeString("state", "frozen");
            xml.WriteEndElement();
            xml.WriteEndElement();
            xml.WriteEndElement();
        }

        xml.WriteStartElement("sheetData", MainNamespace);

        var rowNumber = 1;
        if (table.Headers.Count > 0)
        {
            WriteRow(xml, rowNumber++, table.Headers, HeaderStyle);
        }

        foreach (var row in table.Rows)
        {
            WriteRow(xml, rowNumber++, row, style: null);
        }

        xml.WriteEndElement(); // sheetData
        xml.WriteEndElement(); // worksheet
        xml.WriteEndDocument();
    }

    private static void WriteRow<T>(XmlWriter xml, int rowNumber, IReadOnlyList<T> values, int? style)
    {
        xml.WriteStartElement("row", MainNamespace);
        xml.WriteAttributeString("r", rowNumber.ToString(CultureInfo.InvariantCulture));

        for (var column = 0; column < values.Count; column++)
        {
            WriteCell(xml, $"{ColumnName(column)}{rowNumber}", values[column], style);
        }

        xml.WriteEndElement();
    }

    private static void WriteCell(XmlWriter xml, string reference, object value, int? style)
    {
        if (value is null)
            return; // empty cell

        xml.WriteStartElement("c", MainNamespace);
        xml.WriteAttributeString("r", reference);

        switch (value)
        {
            case bool b:
                xml.WriteAttributeString("t", "b");
                WriteStyle(xml, style);
                xml.WriteElementString("v", MainNamespace, b ? "1" : "0");
                break;

            case DateTime dateTime:
                WriteStyle(xml, style ?? DateStyle);
                xml.WriteElementString("v", MainNamespace, dateTime.ToOADate().ToString(CultureInfo.InvariantCulture));
                break;

            case DateTimeOffset dateTimeOffset:
                WriteStyle(xml, style ?? DateStyle);
                xml.WriteElementString("v", MainNamespace, dateTimeOffset.DateTime.ToOADate().ToString(CultureInfo.InvariantCulture));
                break;

            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                WriteStyle(xml, style);
                xml.WriteElementString("v", MainNamespace, Convert.ToString(value, CultureInfo.InvariantCulture));
                break;

            default:
                xml.WriteAttributeString("t", "inlineStr");
                WriteStyle(xml, style);
                xml.WriteStartElement("is", MainNamespace);
                xml.WriteStartElement("t", MainNamespace);
                xml.WriteAttributeString("xml", "space", null, "preserve");
                xml.WriteString(Convert.ToString(value, CultureInfo.InvariantCulture));
                xml.WriteEndElement();
                xml.WriteEndElement();
                break;
        }

        xml.WriteEndElement();
    }

    private static void WriteStyle(XmlWriter xml, int? style)
    {
        if (style is not null)
            xml.WriteAttributeString("s", style.Value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>0 → A, 25 → Z, 26 → AA, ...</summary>
    internal static string ColumnName(int index)
    {
        var name = string.Empty;
        for (var i = index + 1; i > 0; i = (i - 1) / 26)
        {
            name = (char)('A' + (i - 1) % 26) + name;
        }

        return name;
    }

    private static void WritePart(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Workbook(string sheetName) =>
        $"""
         <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
         <workbook xmlns="{MainNamespace}" xmlns:r="{RelationshipsNamespace}"><sheets><sheet name="{SecurityElementEscape(sheetName)}" sheetId="1" r:id="rId1"/></sheets></workbook>
         """;

    private static string SecurityElementEscape(string value) => System.Security.SecurityElement.Escape(value);

    private const string ContentTypes =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>
        """;

    private const string RootRelationships =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
        """;

    private const string WorkbookRelationships =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>
        """;

    // cellXfs: 0 = default, 1 = bold header, 2 = date (yyyy-mm-dd)
    private const string Styles =
        """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><numFmts count="1"><numFmt numFmtId="164" formatCode="yyyy-mm-dd"/></numFmts><fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="3"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/><xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/></cellXfs><cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>
        """;
}
