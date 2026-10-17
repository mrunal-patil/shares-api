using System;

namespace Shares.Domain.Entities;

public class QuarterlyRevenue
{
    public string Ticker { get; set; }
    public DateTime QuarterEndDate { get; set; }
    public decimal Revenue { get; set; }
    public string Currency { get; set; }
}