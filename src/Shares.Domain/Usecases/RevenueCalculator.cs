using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shares.Domain.Entities;
using Shares.Domain.Ports;

namespace Shares.Domain.Usecases;

public class RevenueCalculator(IDownloadRevenue downloadRevenue)
{
    private const int NumberOfQuarters = 4;

    public async Task<Matrix> Get()
    {
        var matrix = new Matrix();
        foreach (var ticker in Constants.CurrentPerformanceTickers)
        {
            matrix.Tickers.Add(ticker);

            List<decimal?> revenues;
            try
            {
                var quarterlyRevenues = await downloadRevenue.GetLastQuarters(ticker);

                // Newest quarter first, in millions of the reporting currency
                revenues = quarterlyRevenues
                    .OrderByDescending(q => q.QuarterEndDate)
                    .Take(NumberOfQuarters)
                    .Select(q => (decimal?)q.Revenue)
                    .ToList();
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Failed to download revenue for {ticker}: {exception.Message}");
                revenues = [];
            }

            // Matrix.AddColumn requires every column to have the same length
            while (revenues.Count < NumberOfQuarters)
                revenues.Add(null);

            matrix.AddColumn(revenues);
        }

        return matrix;
    }
}