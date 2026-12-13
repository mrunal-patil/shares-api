using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Shares.Domain.Entities
{
    public class Matrix
    {
        public List<string> Tickers { get; } = [];
        public List<Row> Rows { get; } = [];

        /// <summary>
        /// True when each ticker is a column (built with AddColumn), false when each ticker is a row (built with AddRow).
        /// Not part of the JSON response; the Excel export uses it to lay out the sheet.
        /// </summary>
        [JsonIgnore]
        public bool TickersAreColumns { get; private set; }

        public void AddRow(List<decimal?> valuesOfTheRow)
        {
            ArgumentNullException.ThrowIfNull(valuesOfTheRow);

            Rows.Add(new Row(valuesOfTheRow));
        }

        public void AddColumn(List<decimal?> valuesOfTheColumn)
        {
            TickersAreColumns = true;

            if (Rows.Count < valuesOfTheColumn.Count)
            {
                var rowsToAdd = valuesOfTheColumn.Count - Rows.Count;
                while (rowsToAdd > 0)
                {
                    AddRow([]);
                    rowsToAdd--;
                }
            }

            for (var i = 0; i < Rows.Count; i++)
            {
                Rows[i].Elements.Add(valuesOfTheColumn[i]);
            }
        }
    }

    public class Row(List<decimal?> elements)
    {
        public List<decimal?> Elements { get; } = elements ?? [];
    }
}
