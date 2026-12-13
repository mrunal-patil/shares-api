using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace Shares.WebService.Excel;

/// <summary>
/// Writes any endpoint's response as an .xlsx download. Registered as the first formatter,
/// so it is the default; clients get JSON with ?format=json or Accept: application/json.
/// </summary>
public class XlsxOutputFormatter : OutputFormatter
{
    public const string MediaType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public XlsxOutputFormatter()
    {
        SupportedMediaTypes.Add(MediaType);
    }

    // Errors (exceptions, problem details, plain messages) stay JSON/text
    protected override bool CanWriteType(Type type) =>
        type is not null &&
        type != typeof(string) &&
        !typeof(Exception).IsAssignableFrom(type) &&
        !typeof(ProblemDetails).IsAssignableFrom(type);

    public override async Task WriteResponseBodyAsync(OutputFormatterWriteContext context)
    {
        var response = context.HttpContext.Response;
        response.Headers.ContentDisposition = $"attachment; filename=\"{FileName(context.HttpContext.Request.Path.Value)}\"";

        // ZipArchive writes synchronously, and Kestrel only allows async writes, so build it in memory first
        using var buffer = new MemoryStream();
        XlsxWriter.Write(ExcelTable.From(context.Object), buffer);
        buffer.Position = 0;
        await buffer.CopyToAsync(response.Body);
    }

    // "/Revenue-Last-Four-Quarters" → "Revenue-Last-Four-Quarters-2026-12-13.xlsx"
    private static string FileName(string path)
    {
        var name = new string((path ?? string.Empty)
            .Trim('/')
            .Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-')
            .ToArray());

        if (string.IsNullOrEmpty(name))
            name = "Shares";

        return $"{name}-{DateTime.Today:yyyy-MM-dd}.xlsx";
    }
}
