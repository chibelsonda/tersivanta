using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using Microsoft.VisualBasic.FileIO;

namespace Tersivanta.Api.Features.Imports.Services;

public static class ImportFileReader
{
    public const int MaximumRows = 500;
    public const int MaximumBytes = 2 * 1024 * 1024;
    private const int MaximumColumns = 30;
    private const int MaximumXmlBytes = 4 * 1024 * 1024;

    public static IReadOnlyList<string[]> Read(byte[] content, string fileName)
    {
        using var stream = new MemoryStream(content, writable: false);
        var rows = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".csv" => ReadCsv(stream),
            ".xlsx" => ReadXlsx(stream),
            _ => throw new InvalidOperationException("Upload a CSV or an Excel .xlsx workbook."),
        };
        if (rows.Count is < 2 or > MaximumRows + 1)
            throw new InvalidOperationException($"The file must contain a header and 1 to {MaximumRows} data rows.");
        if (rows.Any(row => row.Length > MaximumColumns || row.Any(cell => cell.Length > 1000)))
            throw new InvalidOperationException("The file exceeds column or cell limits.");

        return rows;
    }

    private static List<string[]> ReadCsv(Stream stream)
    {
        using var parser = new TextFieldParser(stream) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
        parser.SetDelimiters(",");
        var rows = new List<string[]>();
        try
        {
            while (!parser.EndOfData && rows.Count <= MaximumRows + 1)
            {
                var fields = parser.ReadFields();
                if (fields is not null) rows.Add(fields);
            }
        }
        catch (MalformedLineException)
        {
            throw new InvalidOperationException($"CSV quoting is invalid at row {parser.ErrorLineNumber}.");
        }

        return rows;
    }

    private static List<string[]> ReadXlsx(Stream stream)
    {
        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            var workbook = archive.GetEntry("xl/worksheets/sheet1.xml")
                ?? throw new InvalidOperationException("The workbook does not have a first worksheet.");
            XNamespace sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var strings = archive.GetEntry("xl/sharedStrings.xml") is { } entry
                ? ReadXml(entry).Root!.Elements(sheet + "si").Select(item => string.Concat(item.Descendants(sheet + "t").Select(text => text.Value))).ToArray()
                : [];
            var rows = new List<string[]>();
            foreach (var row in ReadXml(workbook).Descendants(sheet + "row").Take(MaximumRows + 2))
            {
                var cells = new List<string>();
                foreach (var cell in row.Elements(sheet + "c").Take(MaximumColumns + 1))
                {
                    if (cell.Element(sheet + "f") != null)
                        throw new InvalidOperationException("Replace workbook formulas with their values before importing.");
                    var address = cell.Attribute("r")?.Value ?? "";
                    var column = 0;
                    foreach (var character in address.TakeWhile(character => character is >= 'A' and <= 'Z'))
                    {
                        column = column * 26 + (character - 'A' + 1);
                        if (column > MaximumColumns) throw new InvalidOperationException("Too many workbook columns.");
                    }
                    while (cells.Count < column - 1) cells.Add("");
                    var value = cell.Element(sheet + "v")?.Value ?? "";
                    var type = cell.Attribute("t")?.Value;
                    cells.Add(type switch
                    {
                        "s" when int.TryParse(value, out var index) && index >= 0 && index < strings.Length => strings[index],
                        "inlineStr" => string.Concat(cell.Descendants(sheet + "t").Select(item => item.Value)),
                        _ => value,
                    });
                }
                if (cells.Any(cell => !string.IsNullOrWhiteSpace(cell))) rows.Add(cells.ToArray());
            }
            return rows;
        }
        catch (Exception exception) when (exception is InvalidDataException or XmlException)
        {
            throw new InvalidOperationException("The workbook has invalid or unsupported Excel content.");
        }
    }

    private static XDocument ReadXml(ZipArchiveEntry entry)
    {
        if (entry.Length > MaximumXmlBytes) throw new InvalidOperationException("The workbook expands beyond the supported size.");
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = MaximumXmlBytes });
        return XDocument.Load(reader);
    }
}
