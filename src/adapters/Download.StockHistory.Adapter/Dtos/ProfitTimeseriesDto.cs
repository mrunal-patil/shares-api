using System.Collections.Generic;
using Newtonsoft.Json;

namespace Download.StockHistory.Adapter.Dtos;

public class ProfitTimeseriesDto
{
    public ProfitTimeseries Timeseries { get; set; }
}

public class ProfitTimeseries
{
    public List<ProfitTimeseriesResult> Result { get; set; }
}

public class ProfitTimeseriesResult
{
    [JsonProperty("quarterlyNetIncome")]
    public List<ProfitValue> QuarterlyNetIncome { get; set; }
}

public class ProfitValue
{
    [JsonProperty("asOfDate")]
    public string AsOfDate { get; set; }

    [JsonProperty("currencyCode")]
    public string CurrencyCode { get; set; }

    [JsonProperty("reportedValue")]
    public ReportedValue ReportedValue { get; set; }
}
