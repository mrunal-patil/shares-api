using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Moq;
using Shares.Domain;
using Shares.Domain.Entities;
using Shares.Domain.Services;
using Shares.Domain.Usecases;
using Xunit;
using static Shares.Domain.Tests.Helpers.StockHistoryBuilder;
using StockHistoryDownloaderMock = Shares.Domain.Tests.Helpers.StockHistoryDownloaderMock;

// Use case: GetCyclesByPercentageAndDateInterval
namespace WhenGettingCyclesByPercentageAndDateInterval;

public abstract class TestContext
{
    protected readonly Mock<ICreateCycles> CyclesCreator = new();

    protected static readonly StockHistory[] AnyHistory = [Day(2024, 1, 1, 100m), Day(2024, 1, 2, 90m)];

    protected TestContext() => CyclesCreatorReturns(_ => 0);

    /// <summary>
    /// Makes the cycles creator return the given number of real cycles for a percentage interval,
    /// plus one cycle without stock history, which must not be counted.
    /// </summary>
    protected void CyclesCreatorReturns(Func<PercentageInterval, int> numberOfCycles) =>
        CyclesCreator
            .Setup(c => c.Create(It.IsAny<IReadOnlyCollection<StockHistory>>(), It.IsAny<PercentageInterval>(), It.IsAny<YearInterval>()))
            .Returns((IReadOnlyCollection<StockHistory> _, PercentageInterval percentageInterval, YearInterval yearInterval) =>
                Enumerable.Range(0, numberOfCycles(percentageInterval))
                    .Select(_ => new Cycle(AnyHistory, percentageInterval, yearInterval))
                    .Append(new Cycle(null, percentageInterval, yearInterval))
                    .ToList());

    /// <summary>
    /// A row has a cell per percentage interval (ascending) and, within that, per year interval (most recent first).
    /// </summary>
    protected static List<decimal?> ExpectedRow(Func<PercentageInterval, int> numberOfCycles) =>
        Constants.PercentageIntervals.OrderBy(p => p.LowerLimit)
            .SelectMany(p => Constants.YearIntervals.OrderByDescending(y => y.UpperLimit)
                .Select(_ => (decimal?)numberOfCycles(p)))
            .ToList();
}

public class GivenStockHistoryForEveryTicker : TestContext
{
    [Fact]
    public async Task ShouldAddEveryCurrentPerformanceTickerWithARowEach()
    {
        var sut = new GetCyclesByPercentageAndDateInterval(CyclesCreator.Object,
            StockHistoryDownloaderMock.ReturningForEveryTicker(AnyHistory).Object);

        var matrix = await sut.Create();

        matrix.Tickers.Should().Equal(Constants.CurrentPerformanceTickers);
        matrix.Rows.Should().HaveCount(Constants.CurrentPerformanceTickers.Count);
    }

    [Fact]
    public async Task ShouldDownloadTheHistoryOfEveryTickerForEveryYearInterval()
    {
        var downloader = StockHistoryDownloaderMock.ReturningForEveryTicker(AnyHistory);
        var sut = new GetCyclesByPercentageAndDateInterval(CyclesCreator.Object, downloader.Object);

        await sut.Create();

        foreach (var ticker in Constants.CurrentPerformanceTickers.Distinct())
        foreach (var yearInterval in Constants.YearIntervals)
        {
            downloader.Verify(d => d.GetByDateAndTicker(yearInterval.LowerLimit, yearInterval.UpperLimit, ticker),
                Times.Exactly(Constants.CurrentPerformanceTickers.Count(t => t == ticker)));
        }
    }

    [Fact]
    public async Task ShouldCreateCyclesFromTheDownloadedHistoryForEveryPercentageAndYearInterval()
    {
        var history = new[] { Day(2024, 3, 1, 50m, ticker: "ASML") };
        var sut = new GetCyclesByPercentageAndDateInterval(CyclesCreator.Object,
            StockHistoryDownloaderMock.Returning("ASML", history).Object);

        await sut.Create();

        foreach (var yearInterval in Constants.YearIntervals)
        foreach (var percentageInterval in Constants.PercentageIntervals)
        {
            CyclesCreator.Verify(c => c.Create(
                    It.Is<IReadOnlyCollection<StockHistory>>(h => h.SequenceEqual(history)), percentageInterval, yearInterval),
                Times.Once);
        }
    }
}

public class GivenCyclesForSomePercentageIntervals : TestContext
{
    [Fact]
    public async Task ShouldCountTheCyclesWithStockHistoryPerPercentageAndYearInterval()
    {
        int NumberOfCycles(PercentageInterval p) => p.LowerLimit switch { 3 => 2, 10 => 1, 40 => 3, _ => 0 };
        CyclesCreatorReturns(NumberOfCycles);
        var sut = new GetCyclesByPercentageAndDateInterval(CyclesCreator.Object,
            StockHistoryDownloaderMock.ReturningForEveryTicker(AnyHistory).Object);

        var matrix = await sut.Create();

        matrix.Rows.Should().AllSatisfy(r => r.Elements.Should().Equal(ExpectedRow(NumberOfCycles)));
    }
}

public class GivenNoCycles : TestContext
{
    [Fact]
    public async Task ShouldFillEveryRowWithZeros()
    {
        var sut = new GetCyclesByPercentageAndDateInterval(CyclesCreator.Object,
            StockHistoryDownloaderMock.ReturningForEveryTicker(AnyHistory).Object);

        var matrix = await sut.Create();

        matrix.Rows.Should().AllSatisfy(r => r.Elements.Should().Equal(ExpectedRow(_ => 0)));
    }
}

public class GivenDownloadingTheHistoryFails : TestContext
{
    [Fact]
    public async Task ShouldCreateCyclesFromAnEmptyHistoryInstead()
    {
        var sut = new GetCyclesByPercentageAndDateInterval(CyclesCreator.Object, StockHistoryDownloaderMock.Throwing().Object);

        var matrix = await sut.Create();

        matrix.Rows.Should().HaveCount(Constants.CurrentPerformanceTickers.Count);
        CyclesCreator.Verify(c => c.Create(
                It.Is<IReadOnlyCollection<StockHistory>>(h => h.Count == 0), It.IsAny<PercentageInterval>(), It.IsAny<YearInterval>()),
            Times.Exactly(Constants.CurrentPerformanceTickers.Count * Constants.YearIntervals.Count * Constants.PercentageIntervals.Count));
    }
}
