namespace Shares.Domain.Entities;

public class Profit
{
    public string Ticker { get; set; }

    /// <summary>
    /// Net income summed over the last four reported quarters, in billions of the reporting currency.
    /// </summary>
    public decimal? ProfitLastFourQuarters { get; set; }

    /// <summary>
    /// Reporting currency of the total, as given by Yahoo (e.g. USD, EUR).
    /// </summary>
    public string Currency { get; set; }
}
