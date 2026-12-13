namespace Shares.Domain.Entities;

public class Revenue
{
    public string Ticker { get; set; }

    /// <summary>
    /// Sum of the last four reported quarters, in billions of the reporting currency.
    /// </summary>
    public decimal? RevenueLastFourQuarters { get; set; }

    /// <summary>
    /// Reporting currency of the total, as given by Yahoo (e.g. USD, EUR).
    /// </summary>
    public string Currency { get; set; }
}
