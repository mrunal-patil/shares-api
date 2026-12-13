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

public class RevenueDownloader(HttpClient httpClient) : IDownloadRevenue
{
    public async Task<IReadOnlyCollection<QuarterlyRevenue>> GetLastQuarters(string ticker)
    {
        Console.WriteLine($"Ticker: {ticker}");

        var period1 = DateTimeOffset.UtcNow.AddYears(-2).ToUnixTimeSeconds();
        var period2 = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var url = $"{Uri.EscapeDataString(ticker.ToUpper())}?type=quarterlyOperatingRevenue&period1={period1}&period2={period2}";

        var response = await httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var revenueTimeseriesDto = JsonConvert.DeserializeObject<RevenueTimeseriesDto>(await response.Content.ReadAsStringAsync());
        var revenueValues = revenueTimeseriesDto?.Timeseries?.Result?
            .FirstOrDefault(r => r.QuarterlyOperatingRevenue != null)?
            .QuarterlyOperatingRevenue ?? [];

        return revenueValues
            .Where(v => v?.ReportedValue?.Raw != null)
            .Select(v => new QuarterlyRevenue
            {
                Ticker = ticker,
                QuarterEndDate = DateTime.ParseExact(v.AsOfDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                Revenue = v.ReportedValue.Raw.Value,
                Currency = v.CurrencyCode
            })
            .ToList();
    }
}
