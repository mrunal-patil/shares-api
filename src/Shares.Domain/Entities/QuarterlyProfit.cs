using System;

namespace Shares.Domain.Entities;

public class QuarterlyProfit
{
    public string Ticker { get; set; }
    public DateTime QuarterEndDate { get; set; }
    public decimal NetIncome { get; set; }
    public string Currency { get; set; }
}
