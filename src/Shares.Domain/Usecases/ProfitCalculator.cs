using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shares.Domain.Entities;
using Shares.Domain.Ports;

namespace Shares.Domain.Usecases;

public class ProfitCalculator(IDownloadProfit downloadProfit)
{
    private const int NumberOfQuarters = 4;
    private const decimal OneBillion = 1_000_000_000m;

    public async Task<IReadOnlyCollection<Profit>> GetAll()
    {
        var profits = new List<Profit>();
        foreach (var ticker in Constants.CurrentPerformanceTickers)
        {
            decimal? totalProfit = null;
            string currency = null;
            try
            {
                var lastQuarters = (await downloadProfit.GetLastQuarters(ticker))
                    .OrderByDescending(q => q.QuarterEndDate)
                    .Take(NumberOfQuarters)
                    .ToList();

                // Missing quarters count as 0; total is in billions of the reporting currency
                if (lastQuarters.Count != 0)
                {
                    totalProfit = Math.Round(lastQuarters.Sum(q => q.NetIncome) / OneBillion, 2);
                    currency = lastQuarters[0].Currency;
                }
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Failed to download profit for {ticker}: {exception.Message}");
            }

            profits.Add(new Profit
            {
                Ticker = ticker,
                ProfitLastFourQuarters = totalProfit,
                Currency = currency
            });
        }

        return profits;
    }
}
