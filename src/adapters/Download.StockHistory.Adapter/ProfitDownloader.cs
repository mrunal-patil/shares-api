using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Download.StockHistory.Adapter.Dtos;
using Newtonsoft.Json;
using Shares.Domain.Entities;
using Shares.Domain.Ports;

namespace Download.StockHistory.Adapter;

public class ProfitDownloader(HttpClient httpClient) : IDownloadProfit
{
    public async Task<IReadOnlyCollection<QuarterlyProfit>> GetLastQuarters(string ticker)
    {
        var period1 = DateTimeOffset.UtcNow.AddYears(-2).ToUnixTimeSeconds();
        var period2 = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var url = $"{Uri.EscapeDataString(ticker.ToUpper())}?type=quarterlyNetIncome&period1={period1}&period2={period2}";

        var response = await httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var profitTimeseriesDto = JsonConvert.DeserializeObject<ProfitTimeseriesDto>(await response.Content.ReadAsStringAsync());
        var profitValues = profitTimeseriesDto?.Timeseries?.Result?
            .FirstOrDefault(r => r.QuarterlyNetIncome != null)?
            .QuarterlyNetIncome ?? [];

        return profitValues
            .Where(v => v?.ReportedValue?.Raw != null)
            .Select(v => new QuarterlyProfit
            {
                Ticker = ticker,
                QuarterEndDate = DateTime.ParseExact(v.AsOfDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                NetIncome = v.ReportedValue.Raw.Value,
                Currency = v.CurrencyCode
            })
            .ToList();
    }
}
