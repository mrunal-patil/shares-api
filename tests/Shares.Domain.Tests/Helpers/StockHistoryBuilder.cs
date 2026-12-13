using System;
using Shares.Domain.Entities;

namespace Shares.Domain.Tests.Helpers;

public static class StockHistoryBuilder
{
    public static StockHistory Day(int year, int month, int day, decimal closingPrice, decimal? lowestPrice = null, string ticker = "AAPL") =>
        new(ticker, new DateTime(year, month, day), closingPrice, lowestPrice ?? closingPrice);
}
