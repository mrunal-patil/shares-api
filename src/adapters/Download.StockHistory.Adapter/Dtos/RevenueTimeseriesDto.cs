using System.Collections.Generic;
using Newtonsoft.Json;

namespace Download.StockHistory.Adapter.Dtos;

public class RevenueTimeseriesDto
{
    public Timeseries Timeseries { get; set; }
}

public class Timeseries
{
    public List<TimeseriesResult> Result { get; set; }
}

public class TimeseriesResult
{
    [JsonProperty("quarterlyOperatingRevenue")]
    public List<RevenueValue> QuarterlyOperatingRevenue { get; set; }
}

public class RevenueValue
{
    [JsonProperty("asOfDate")]
    public string AsOfDate { get; set; }

    [JsonProperty("currencyCode")]
    public string CurrencyCode { get; set; }

    [JsonProperty("reportedValue")]
    public ReportedValue ReportedValue { get; set; }
}

public class ReportedValue
{
    [JsonProperty("raw")]
    public decimal? Raw { get; set; }
}
