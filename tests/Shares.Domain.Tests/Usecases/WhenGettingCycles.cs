using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Moq;
using Shares.Domain.Usecases;
using Xunit;
using static Shares.Domain.Tests.Helpers.StockHistoryBuilder;
using StockHistoryDownloaderMock = Shares.Domain.Tests.Helpers.StockHistoryDownloaderMock;

// Use case: GetCycles
namespace WhenGettingCycles;

public class GivenAStartDateEndDateAndTicker
{
    [Fact]
    public async Task ShouldDownloadTheStockHistoryForThem()
    {
        var downloader = StockHistoryDownloaderMock.Returning("AAPL");
        var sut = new GetCycles(downloader.Object);

        await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        downloader.Verify(d => d.GetByDateAndTicker(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL"), Times.Once);
    }
}

public class GivenNoStockHistory
{
    [Fact]
    public async Task ShouldReturnNoCycles()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL").Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Should().BeEmpty();
    }
}

public class GivenThePriceNeverDrops
{
    [Fact]
    public async Task ShouldReturnNoCycles()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 100m), Day(2024, 1, 3, 110m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Should().BeEmpty();
    }
}

public class GivenThePriceDropsAndRecovers
{
    [Fact]
    public async Task ShouldReturnACycleFromTheLastDayBeforeTheDropUntilTheRecovery()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 90m), Day(2024, 1, 2, 100m), Day(2024, 1, 3, 80m),
            Day(2024, 1, 4, 95m), Day(2024, 1, 5, 100m), Day(2024, 1, 6, 105m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        var cycle = cycles.Should().ContainSingle().Subject;
        cycle.StockHistory.Select(s => s.Date.Day).Should().Equal(2, 3, 4, 5);
        cycle.PercentageInterval.Should().BeNull();
        cycle.YearInterval.Should().BeNull();
    }

    [Fact]
    public async Task ShouldOrderTheStockHistoryByDateFirst()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 3, 100m), Day(2024, 1, 1, 100m), Day(2024, 1, 2, 80m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Should().ContainSingle().Which.StockHistory.Select(s => s.Date.Day).Should().Equal(1, 2, 3);
    }
}

public class GivenThePriceDropsAndRecoversTwice
{
    [Fact]
    public async Task ShouldReturnACycleForEachDrop()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 90m), Day(2024, 1, 3, 100m),
            Day(2024, 1, 4, 110m), Day(2024, 1, 5, 105m), Day(2024, 1, 6, 111m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Select(c => c.StockHistory.Select(s => s.Date.Day)).Should().BeEquivalentTo(
            new[] { new[] { 1, 2, 3 }, new[] { 4, 5, 6 } },
            options => options.WithStrictOrdering());
    }
}

public class GivenANewDropStartsOnTheDayThePriceRecovered
{
    [Fact]
    public async Task ShouldStartTheNextCycleOnTheRecoveryDay()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 90m), Day(2024, 1, 3, 100m),
            Day(2024, 1, 4, 95m), Day(2024, 1, 5, 100m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Select(c => c.StockHistory.Select(s => s.Date.Day)).Should().BeEquivalentTo(
            new[] { new[] { 1, 2, 3 }, new[] { 3, 4, 5 } },
            options => options.WithStrictOrdering());
    }
}

public class GivenThePriceDropsOnTheFirstDayAndNeverRecovers
{
    [Fact]
    public async Task ShouldReturnTheOngoingCycleUntilTheLastDay()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 90m), Day(2024, 1, 3, 95m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Should().ContainSingle().Which.StockHistory.Select(s => s.Date.Day).Should().Equal(1, 2, 3);
    }
}

public class GivenALaterDropThatNeverRecovers
{
    [Fact]
    public async Task ShouldReturnTheOngoingCycleUntilTheLastDay()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 90m), Day(2024, 1, 2, 100m), Day(2024, 1, 3, 80m), Day(2024, 1, 4, 85m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Should().ContainSingle().Which.StockHistory.Select(s => s.Date.Day).Should().Equal(2, 3, 4);
    }

    [Fact]
    public async Task ShouldKeepTheRecoveredCyclesBeforeIt()
    {
        var sut = new GetCycles(StockHistoryDownloaderMock.Returning("AAPL",
            Day(2024, 1, 1, 100m), Day(2024, 1, 2, 90m), Day(2024, 1, 3, 100m),
            Day(2024, 1, 4, 110m), Day(2024, 1, 5, 105m)).Object);

        var cycles = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        cycles.Select(c => c.StockHistory.Select(s => s.Date.Day)).Should().BeEquivalentTo(
            new[] { new[] { 1, 2, 3 }, new[] { 4, 5 } },
            options => options.WithStrictOrdering());
    }
}
