using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Moq;
using Shares.Domain;
using Shares.Domain.Entities;
using Shares.Domain.Usecases;
using Xunit;
using static Shares.Domain.Tests.Helpers.StockHistoryBuilder;
using StockHistoryDownloaderMock = Shares.Domain.Tests.Helpers.StockHistoryDownloaderMock;

// Use case: AverageCalculator
namespace WhenCalculatingAverages;

public class GivenAnyAveragingPeriod
{
    [Fact]
    public async Task ShouldAddEveryStockAverageTickerAsAColumn()
    {
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML").Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        matrix.Tickers.Should().Equal(Constants.StockAverageTickers);
        matrix.Rows.Should().AllSatisfy(r => r.Elements.Should().HaveCount(Constants.StockAverageTickers.Count));
    }

    [Fact]
    public async Task ShouldDownloadTheHistoryOfEveryTickerFrom1996UntilToday()
    {
        var downloader = StockHistoryDownloaderMock.Returning("ASML");
        var sut = new AverageCalculator(downloader.Object);

        await sut.Get(AveragedOver.OneQuarter);

        foreach (var ticker in Constants.StockAverageTickers.Distinct())
        {
            downloader.Verify(d => d.GetByDateAndTicker(new DateTime(1996, 1, 1), DateTime.Today, ticker),
                Times.Exactly(Constants.StockAverageTickers.Count(t => t == ticker)));
        }
    }

    [Fact]
    public async Task ShouldAddOneRowForEveryQuarterFrom1996UntilToday()
    {
        var today = DateTime.Today;
        var quartersSince1996 = ((today.Year - 1996) * 12 + today.Month - 1) / 3 + 1;
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML").Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        matrix.Rows.Should().HaveCount(quartersSince1996);
    }

    [Fact]
    public async Task ShouldKeepTheAveragesOfEachTickerInItsOwnColumn()
    {
        var downloader = StockHistoryDownloaderMock.Returning(new Dictionary<string, StockHistory[]>
        {
            ["ASML"] = [Day(1996, 2, 1, 10m)],
            ["NVDA"] = [Day(1996, 2, 1, 20m)]
        });
        var sut = new AverageCalculator(downloader.Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        var firstQuarter = matrix.Rows[0].Elements;
        firstQuarter[Constants.StockAverageTickers.IndexOf("ASML")].Should().Be(10m);
        firstQuarter[Constants.StockAverageTickers.IndexOf("NVDA")].Should().Be(20m);
        firstQuarter[Constants.StockAverageTickers.IndexOf("AAPL")].Should().BeNull();
    }
}

public class GivenAveragedOverOneQuarter
{
    private static readonly int Column = Constants.StockAverageTickers.IndexOf("ASML");

    [Fact]
    public async Task ShouldAverageTheClosingPricesOfEachQuarter()
    {
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML",
            Day(1996, 1, 10, 10m), Day(1996, 2, 10, 20m), Day(1996, 4, 10, 30m), Day(1996, 7, 10, 40m)).Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        matrix.Rows.Take(4).Select(r => r.Elements[Column]).Should().Equal(15m, 30m, 40m, null);
    }

    [Fact]
    public async Task ShouldCountAPriceOnTheFirstDayOfAQuarterInThatQuarterOnly()
    {
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML",
            Day(1996, 1, 1, 10m), Day(1996, 4, 1, 20m)).Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        matrix.Rows.Take(2).Select(r => r.Elements[Column]).Should().Equal(10m, 20m);
    }

    [Fact]
    public async Task ShouldRoundTheAverageToTwoDecimals()
    {
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML",
            Day(1996, 1, 2, 10.00m), Day(1996, 1, 3, 10.01m), Day(1996, 1, 4, 10.01m)).Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        matrix.Rows[0].Elements[Column].Should().Be(10.01m);
    }

    [Fact]
    public async Task ShouldLeaveTheCellEmptyForAQuarterWithoutPrices()
    {
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML", Day(1996, 7, 10, 10m)).Object);

        var matrix = await sut.Get(AveragedOver.OneQuarter);

        matrix.Rows.Take(3).Select(r => r.Elements[Column]).Should().Equal(null, null, 10m);
    }
}

public class GivenAveragedOverTwoQuarters
{
    [Fact]
    public async Task ShouldAverageASixMonthWindowThatMovesOneQuarterPerRow()
    {
        var column = Constants.StockAverageTickers.IndexOf("ASML");
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML",
            Day(1996, 2, 1, 10m), Day(1996, 5, 1, 20m), Day(1996, 8, 1, 30m)).Object);

        var matrix = await sut.Get(AveragedOver.TwoQuarters);

        matrix.Rows.Take(4).Select(r => r.Elements[column]).Should().Equal(15m, 25m, 30m, null);
    }
}

public class GivenAveragedOverAYear
{
    [Fact]
    public async Task ShouldAverageATwelveMonthWindowThatMovesOneQuarterPerRow()
    {
        var column = Constants.StockAverageTickers.IndexOf("ASML");
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML",
            Day(1996, 2, 1, 10m), Day(1996, 5, 1, 20m), Day(1996, 8, 1, 30m), Day(1997, 2, 1, 40m)).Object);

        var matrix = await sut.Get(AveragedOver.Year);

        matrix.Rows.Take(5).Select(r => r.Elements[column]).Should().Equal(20m, 30m, 35m, 40m, 40m);
    }
}

public class GivenAnUnknownAveragingPeriod
{
    [Fact]
    public async Task ShouldThrowArgumentOutOfRangeException()
    {
        var sut = new AverageCalculator(StockHistoryDownloaderMock.Returning("ASML").Object);

        var action = () => sut.Get((AveragedOver)99);

        await action.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }
}
