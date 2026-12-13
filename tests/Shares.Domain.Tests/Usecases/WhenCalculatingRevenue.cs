using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Moq;
using Shares.Domain;
using Shares.Domain.Entities;
using Shares.Domain.Ports;
using Shares.Domain.Usecases;
using Xunit;

// Use case: RevenueCalculator
namespace WhenCalculatingRevenue;

public abstract class TestContext
{
    private readonly Dictionary<string, QuarterlyRevenue[]> _quartersByTicker = new();
    private readonly HashSet<string> _failingTickers = [];
    protected readonly Mock<IDownloadRevenue> Downloader = new();

    protected TestContext() =>
        Downloader.Setup(d => d.GetLastQuarters(It.IsAny<string>()))
            .ReturnsAsync((string ticker) =>
            {
                if (_failingTickers.Contains(ticker))
                    throw new InvalidOperationException("Service unavailable");
                return _quartersByTicker.TryGetValue(ticker, out var quarters) ? quarters : Array.Empty<QuarterlyRevenue>();
            });

    protected void GivenQuarters(string ticker, params QuarterlyRevenue[] quarters) => _quartersByTicker[ticker] = quarters;

    protected void GivenDownloadFailsFor(string ticker) => _failingTickers.Add(ticker);

    protected static QuarterlyRevenue Quarter(int year, int month, int day, decimal amount, string currency = "USD") =>
        new() { QuarterEndDate = new DateTime(year, month, day), Revenue = amount, Currency = currency };

    protected async Task<Revenue> GetFor(string ticker) =>
        (await new RevenueCalculator(Downloader.Object).GetAll()).First(r => r.Ticker == ticker);
}

public class GivenAnyTickers : TestContext
{
    [Fact]
    public async Task ShouldReturnOneResultPerCurrentPerformanceTickerInOrder()
    {
        var result = await new RevenueCalculator(Downloader.Object).GetAll();

        result.Select(r => r.Ticker).Should().Equal(Constants.CurrentPerformanceTickers);
    }

    [Fact]
    public async Task ShouldDownloadTheLastQuartersOfEveryTicker()
    {
        await new RevenueCalculator(Downloader.Object).GetAll();

        foreach (var ticker in Constants.CurrentPerformanceTickers.Distinct())
        {
            Downloader.Verify(d => d.GetLastQuarters(ticker),
                Times.Exactly(Constants.CurrentPerformanceTickers.Count(t => t == ticker)));
        }
    }
}

public class GivenMoreThanFourQuarters : TestContext
{
    [Fact]
    public async Task ShouldSumTheFourMostRecentQuartersInBillions()
    {
        GivenQuarters("AAPL",
            Quarter(2024, 6, 30, 2_000_000_000m),
            Quarter(2023, 12, 31, 100_000_000_000m),
            Quarter(2024, 12, 31, 4_000_000_000m),
            Quarter(2024, 3, 31, 1_000_000_000m),
            Quarter(2024, 9, 30, 3_000_000_000m));

        var result = await GetFor("AAPL");

        result.RevenueLastFourQuarters.Should().Be(10.00m);
    }

    [Fact]
    public async Task ShouldUseTheCurrencyOfTheMostRecentQuarter()
    {
        GivenQuarters("AAPL",
            Quarter(2024, 9, 30, 1m, "EUR"),
            Quarter(2024, 12, 31, 1m, "USD"),
            Quarter(2024, 6, 30, 1m, "EUR"),
            Quarter(2024, 3, 31, 1m, "EUR"));

        var result = await GetFor("AAPL");

        result.Currency.Should().Be("USD");
    }
}

public class GivenFewerThanFourQuarters : TestContext
{
    [Fact]
    public async Task ShouldSumTheAvailableQuarters()
    {
        GivenQuarters("AAPL", Quarter(2024, 9, 30, 1_500_000_000m), Quarter(2024, 12, 31, 2_500_000_000m));

        var result = await GetFor("AAPL");

        result.RevenueLastFourQuarters.Should().Be(4.00m);
        result.Currency.Should().Be("USD");
    }
}

public class GivenATotalWithMoreThanTwoDecimals : TestContext
{
    [Fact]
    public async Task ShouldRoundTheTotalToTwoDecimals()
    {
        GivenQuarters("AAPL", Quarter(2024, 12, 31, 1_234_567_890m));

        var result = await GetFor("AAPL");

        result.RevenueLastFourQuarters.Should().Be(1.23m);
    }
}

public class GivenANegativeQuarter : TestContext
{
    [Fact]
    public async Task ShouldSubtractItFromTheTotal()
    {
        GivenQuarters("AAPL", Quarter(2024, 9, 30, 3_000_000_000m), Quarter(2024, 12, 31, -5_000_000_000m));

        var result = await GetFor("AAPL");

        result.RevenueLastFourQuarters.Should().Be(-2.00m);
    }
}

public class GivenNoQuarters : TestContext
{
    [Fact]
    public async Task ShouldLeaveTheTotalAndCurrencyEmpty()
    {
        var result = await GetFor("AAPL");

        result.RevenueLastFourQuarters.Should().BeNull();
        result.Currency.Should().BeNull();
    }
}

public class GivenTheDownloadFailsForATicker : TestContext
{
    [Fact]
    public async Task ShouldLeaveThatTickerEmptyAndCarryOnWithTheOthers()
    {
        GivenDownloadFailsFor("AAPL");
        GivenQuarters("MSFT", Quarter(2024, 12, 31, 7_000_000_000m));

        var aapl = await GetFor("AAPL");
        var msft = await GetFor("MSFT");

        aapl.RevenueLastFourQuarters.Should().BeNull();
        aapl.Currency.Should().BeNull();
        msft.RevenueLastFourQuarters.Should().Be(7.00m);
        msft.Currency.Should().Be("USD");
    }
}
