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
/// Lets every endpoint be downloaded as Excel by adding ?format=xlsx.
/// Only successful responses are switched to Excel; errors keep their normal format.
/// </summary>
public class ExcelFormatFilter : IResultFilter
{
    public const string QueryParameter = "format";
    public const string ExcelFormat = "xlsx";

    public void OnResultExecuting(ResultExecutingContext context)
    {
        var format = context.HttpContext.Request.Query[QueryParameter].ToString();
        if (!string.Equals(format, ExcelFormat, StringComparison.OrdinalIgnoreCase))
            return;

        if (context.Result is ObjectResult result && (result.StatusCode ?? 200) is >= 200 and < 300)
        {
            result.ContentTypes.Clear();
            result.ContentTypes.Add(XlsxOutputFormatter.MediaType);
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
            Description = "Response format: json (default) or xlsx to download an Excel file.",
            Schema = new OpenApiSchema
            {
                Type = "string",
                Enum = new List<IOpenApiAny> { new OpenApiString("json"), new OpenApiString(ExcelFormatFilter.ExcelFormat) },
                Default = new OpenApiString("json")
            }
        });
    }
}
