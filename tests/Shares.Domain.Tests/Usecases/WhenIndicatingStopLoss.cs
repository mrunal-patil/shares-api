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

// Use case: StopLossIndicator
//
// For every stop-loss interval (first dropping point / second dropping point), a cycle holds a sub-cycle when,
// measured from the cycle's starting price, the price:
//   1. drops to or below the first dropping point,
//   2. then drops below the second dropping point,
//   3. then recovers to or above the first dropping point.
// The search restarts after the recovery, from the next price as the new starting price.
// With a starting price of 100 the thresholds of the shallowest interval (7, 4) are 93 and 96,
// and those of the deepest interval (40, 30) are 60 and 70.
namespace WhenIndicatingStopLoss;

public abstract class TestContext
{
    protected readonly Mock<ICreateStopLossCycles> CyclesCreator = new();

    protected TestContext() => CyclesCreatorReturns(new Cycle(null, null, null));

    protected void CyclesCreatorReturns(params Cycle[] cycles) =>
        CyclesCreator.Setup(c => c.Create(It.IsAny<IReadOnlyCollection<StockHistory>>())).Returns(cycles);

    protected void CyclesCreatorReturnsACycleOf(params StockHistory[] stockHistory) =>
        CyclesCreatorReturns(new Cycle(stockHistory, null, null));

    protected StopLossIndicator CreateSut() =>
        new(CyclesCreator.Object, StockHistoryDownloaderMock.ReturningForEveryTicker(Day(2024, 1, 1, 100m)).Object);

    /// <summary>
    /// A row has a cell per stop-loss interval, ordered by its second dropping point,
    /// and within that a cell per year interval, most recent first.
    /// </summary>
    protected static List<decimal?> ExpectedRow(Func<PercentageIntervalForStopLoss, int> numberOfSubCycles) =>
        Constants.PercentageIntervalsForStopLoss.OrderBy(p => p.SecondDroppingPoint)
            .SelectMany(p => Constants.YearIntervals.OrderByDescending(y => y.UpperLimit)
                .Select(_ => (decimal?)numberOfSubCycles(p)))
            .ToList();

    protected static List<decimal?> ExpectedRowForShallowestIntervalOnly(int numberOfSubCycles) =>
        ExpectedRow(p => p.FirstDroppingPoint == 7 ? numberOfSubCycles : 0);

    protected static void EveryRowShouldBe(Matrix matrix, List<decimal?> expectedRow) =>
        matrix.Rows.Should().AllSatisfy(r => r.Elements.Should().Equal(expectedRow));
}

public class GivenAnyStockHistory : TestContext
{
    [Fact]
    public async Task ShouldAddEveryCurrentPerformanceTickerWithARowEach()
    {
        var matrix = await CreateSut().Invoke();

        matrix.Tickers.Should().Equal(Constants.CurrentPerformanceTickers);
        matrix.Rows.Should().HaveCount(Constants.CurrentPerformanceTickers.Count);
    }

    [Fact]
    public async Task ShouldDownloadTheHistoryOfEveryTickerForEveryYearInterval()
    {
        var downloader = StockHistoryDownloaderMock.ReturningForEveryTicker(Day(2024, 1, 1, 100m));
        var sut = new StopLossIndicator(CyclesCreator.Object, downloader.Object);

        await sut.Invoke();

        foreach (var ticker in Constants.CurrentPerformanceTickers.Distinct())
        foreach (var yearInterval in Constants.YearIntervals)
        {
            downloader.Verify(d => d.GetByDateAndTicker(yearInterval.LowerLimit, yearInterval.UpperLimit, ticker),
                Times.Exactly(Constants.CurrentPerformanceTickers.Count(t => t == ticker)));
        }
    }

    [Fact]
    public async Task ShouldCreateCyclesFromTheDownloadedHistoryForEveryStopLossInterval()
    {
        var history = new[] { Day(2024, 3, 1, 50m, ticker: "ASML") };
        var sut = new StopLossIndicator(CyclesCreator.Object, StockHistoryDownloaderMock.Returning("ASML", history).Object);

        await sut.Invoke();

        CyclesCreator.Verify(c => c.Create(It.Is<IReadOnlyCollection<StockHistory>>(h => h.SequenceEqual(history))),
            Times.Exactly(Constants.YearIntervals.Count * Constants.PercentageIntervalsForStopLoss.Count));
    }
}

public class GivenNoCycles : TestContext
{
    [Fact]
    public async Task ShouldFillEveryRowWithZeros()
    {
        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRow(_ => 0));
    }
}

public class GivenACycleThatDropsPastBothPointsAndRecovers : TestContext
{
    [Fact]
    public async Task ShouldCountASubCycleForTheIntervalsItReached()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 94m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRowForShallowestIntervalOnly(1));
    }

    [Fact]
    public async Task ShouldCountASubCycleForEveryIntervalWhenTheDropIsDeepEnough()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 59m), Day(2024, 1, 3, 58m), Day(2024, 1, 4, 100m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRow(_ => 1));
    }

    [Fact]
    public async Task ShouldCountAPriceExactlyAtTheFirstDroppingPointAsADrop()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 93m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 94m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRowForShallowestIntervalOnly(1));
    }

    [Fact]
    public async Task ShouldCountAPriceExactlyAtTheFirstDroppingPointAsARecovery()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 93m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRowForShallowestIntervalOnly(1));
    }
}

public class GivenACycleThatDropsAndRecoversTwice : TestContext
{
    [Fact]
    public async Task ShouldCountTwoSubCyclesMeasuringTheSecondFromItsOwnStartingPrice()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 94m),
            Day(2024, 1, 5, 200m), Day(2024, 1, 6, 186m), Day(2024, 1, 7, 185m), Day(2024, 1, 8, 190m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRowForShallowestIntervalOnly(2));
    }
}

public class GivenSeveralCycles : TestContext
{
    [Fact]
    public async Task ShouldAddUpTheSubCyclesOfEveryCycle()
    {
        CyclesCreatorReturns(
            new Cycle([Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 94m)], null, null),
            new Cycle([Day(2024, 2, 1, 100m), Day(2024, 2, 2, 92m), Day(2024, 2, 3, 91m), Day(2024, 2, 4, 94m)], null, null),
            new Cycle(null, null, null));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRowForShallowestIntervalOnly(2));
    }
}

public class GivenACycleThatNeverReachesTheFirstDroppingPoint : TestContext
{
    [Fact]
    public async Task ShouldCountNoSubCycles()
    {
        CyclesCreatorReturnsACycleOf(Day(2024, 1, 1, 100m), Day(2024, 1, 2, 94m), Day(2024, 1, 3, 100m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRow(_ => 0));
    }
}

public class GivenACycleThatNeverDropsBelowTheSecondDroppingPointAfterTheFirstDrop : TestContext
{
    [Fact]
    public async Task ShouldCountNoSubCycles()
    {
        CyclesCreatorReturnsACycleOf(Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 100m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRow(_ => 0));
    }
}

public class GivenACycleThatNeverRecoversToTheFirstDroppingPoint : TestContext
{
    [Fact]
    public async Task ShouldCountNoSubCycles()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 92.5m));

        var matrix = await CreateSut().Invoke();

        EveryRowShouldBe(matrix, ExpectedRow(_ => 0));
    }
}

public class GivenSubCyclesForEveryTicker : TestContext
{
    [Fact]
    public async Task ShouldCountTheSubCyclesOfEachTickerSeparately()
    {
        CyclesCreatorReturnsACycleOf(
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 92m), Day(2024, 1, 3, 91m), Day(2024, 1, 4, 94m));

        var matrix = await CreateSut().Invoke();

        matrix.Rows.Last().Elements.Should().Equal(ExpectedRowForShallowestIntervalOnly(1));
    }
}

public class GivenDownloadingTheHistoryFails : TestContext
{
    [Fact]
    public async Task ShouldCreateCyclesFromAnEmptyHistoryInstead()
    {
        var sut = new StopLossIndicator(CyclesCreator.Object, StockHistoryDownloaderMock.Throwing().Object);

        var matrix = await sut.Invoke();

        EveryRowShouldBe(matrix, ExpectedRow(_ => 0));
        CyclesCreator.Verify(c => c.Create(It.Is<IReadOnlyCollection<StockHistory>>(h => h.Count == 0)),
            Times.Exactly(Constants.CurrentPerformanceTickers.Count * Constants.YearIntervals.Count * Constants.PercentageIntervalsForStopLoss.Count));
    }
}
