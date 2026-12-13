using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Shares.WebService.Excel;

/// <summary>
/// Picks the response format from ?format=xlsx (the default) or ?format=json.
/// Only successful responses are switched; errors keep their normal format.
/// </summary>
public class ExcelFormatFilter : IResultFilter
{
    public const string QueryParameter = "format";
    public const string ExcelFormat = "xlsx";
    public const string JsonFormat = "json";

    private static readonly Dictionary<string, string> MediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [ExcelFormat] = XlsxOutputFormatter.MediaType,
        [JsonFormat] = "application/json"
    };

    public void OnResultExecuting(ResultExecutingContext context)
    {
        var format = context.HttpContext.Request.Query[QueryParameter].ToString();
        if (!MediaTypes.TryGetValue(format, out var mediaType))
            return;

        if (context.Result is ObjectResult result && (result.StatusCode ?? 200) is >= 200 and < 300)
        {
            result.ContentTypes.Clear();
            result.ContentTypes.Add(mediaType);
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}

/// <summary>Shows the format choice (json / xlsx) on every endpoint in Swagger UI.</summary>
public class ExcelFormatSwaggerFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= new List<OpenApiParameter>();
        if (operation.Parameters.Any(p => p.Name == ExcelFormatFilter.QueryParameter))
            return;

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = ExcelFormatFilter.QueryParameter,
            In = ParameterLocation.Query,
            Required = false,
            Description = "Response format: xlsx (default) downloads an Excel file, json returns JSON.",
            Schema = new OpenApiSchema
            {
                Type = "string",
                Enum = new List<IOpenApiAny> { new OpenApiString(ExcelFormatFilter.ExcelFormat), new OpenApiString(ExcelFormatFilter.JsonFormat) },
                Default = new OpenApiString(ExcelFormatFilter.ExcelFormat)
            }
        });
    }
}
