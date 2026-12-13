using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Shares.Domain.Entities;

namespace Shares.WebService.Excel;

/// <summary>A header row plus data rows, ready to be written to a sheet.</summary>
public sealed record ExcelTable(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<object>> Rows)
{
    /// <summary>
    /// Turns an endpoint's response into a table:
    /// a <see cref="Matrix"/> keeps its tickers as row or column labels,
    /// a list of objects becomes one row per object with a column per property,
    /// and a single object becomes one row.
    /// </summary>
    public static ExcelTable From(object value, MatrixLayout matrixLayout = MatrixLayout.TickersAreRows) => value switch
    {
        null => new ExcelTable([], []),
        Matrix matrix => FromMatrix(matrix, matrixLayout),
        string text => new ExcelTable(["Value"], [[text]]),
        IEnumerable items => FromItems(items.Cast<object>().ToList(), ElementType(items.GetType())),
        _ => FromItems([value], value.GetType())
    };

    private static ExcelTable FromMatrix(Matrix matrix, MatrixLayout layout)
    {
        if (layout == MatrixLayout.TickersAreColumns)
        {
            var headers = matrix.Tickers.ToList();
            var rows = matrix.Rows
                .Select(r => (IReadOnlyList<object>)r.Elements.Cast<object>().ToList())
                .ToList();
            return new ExcelTable(headers, rows);
        }

        // One row per ticker
        var width = matrix.Rows.Count == 0 ? 0 : matrix.Rows.Max(r => r.Elements.Count);
        var rowHeaders = new List<string> { "Ticker" };
        rowHeaders.AddRange(Enumerable.Range(1, width).Select(i => $"Value {i}"));

        var tickerRows = matrix.Rows
            .Select((r, i) =>
            {
                var cells = new List<object> { i < matrix.Tickers.Count ? matrix.Tickers[i] : null };
                cells.AddRange(r.Elements.Cast<object>());
                return (IReadOnlyList<object>)cells;
            })
            .ToList();

        return new ExcelTable(rowHeaders, tickerRows);
    }

    private static ExcelTable FromItems(IReadOnlyList<object> items, Type elementType)
    {
        if (elementType == typeof(object))
            elementType = items.FirstOrDefault(i => i is not null)?.GetType() ?? typeof(object);

        if (IsSimple(elementType))
            return new ExcelTable(["Value"], items.Select(i => (IReadOnlyList<object>)[i]).ToList());

        var properties = elementType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .OrderBy(p => p.MetadataToken)
            .ToList();

        var headers = properties.Select(p => p.Name).ToList();
        var rows = items
            .Select(item => (IReadOnlyList<object>)properties
                .Select(p => item is null ? null : CellValue(p.GetValue(item)))
                .ToList())
            .ToList();

        return new ExcelTable(headers, rows);
    }

    // Nested objects/collections don't fit in a cell; show them as text
    private static object CellValue(object value) =>
        value is null || IsSimple(value.GetType()) ? value : value.ToString();

    private static bool IsSimple(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) ||
               type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(Guid);
    }

    private static Type ElementType(Type enumerableType) =>
        enumerableType.IsArray
            ? enumerableType.GetElementType()!
            : enumerableType.GetInterfaces()
                  .Append(enumerableType)
                  .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                  ?.GetGenericArguments()[0]
              ?? typeof(object);
}
