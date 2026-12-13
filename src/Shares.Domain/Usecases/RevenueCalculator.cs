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
    private const decimal OneBillion = 1_000_000_000m;

    public async Task<IReadOnlyCollection<Revenue>> GetAll()
    {
        var revenues = new List<Revenue>();
        foreach (var ticker in Constants.CurrentPerformanceTickers)
        {
            decimal? totalRevenue = null;
            string currency = null;
            try
            {
                var lastQuarters = (await downloadRevenue.GetLastQuarters(ticker))
                    .OrderByDescending(q => q.QuarterEndDate)
                    .Take(NumberOfQuarters)
                    .ToList();

                // Missing quarters count as 0; total is in billions of the reporting currency
                if (lastQuarters.Count != 0)
                {
                    totalRevenue = Math.Round(lastQuarters.Sum(q => q.Revenue) / OneBillion, 2);
                    currency = lastQuarters[0].Currency;
                }
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Failed to download revenue for {ticker}: {exception.Message}");
            }

            revenues.Add(new Revenue
            {
                Ticker = ticker,
                RevenueLastFourQuarters = totalRevenue,
                Currency = currency
            });
        }

        return revenues;
    }
}
