using System;
using System.Linq;
using System.Threading.Tasks;
using AwesomeAssertions;
using Moq;
using Shares.Domain;
using Shares.Domain.Usecases;
using Xunit;
using static Shares.Domain.Tests.Helpers.StockHistoryBuilder;
using StockHistoryDownloaderMock = Shares.Domain.Tests.Helpers.StockHistoryDownloaderMock;

// Use case: CurrentPerformanceCalculator
namespace WhenCalculatingCurrentPerformance;

public class GivenStockHistoryForEveryTicker
{
    [Fact]
    public async Task ShouldReturnOnePerformancePerCurrentPerformanceTickerInOrder()
    {
        var sut = new CurrentPerformanceCalculator(
            StockHistoryDownloaderMock.ReturningForEveryTicker(Day(2024, 1, 1, 100m)).Object);

        var performances = await sut.Invoke();

        performances.Select(p => p.Ticker).Should().Equal(Constants.CurrentPerformanceTickers);
    }

    [Fact]
    public async Task ShouldDownloadTheHistoryOfEveryTickerFrom1996UntilToday()
    {
        var downloader = StockHistoryDownloaderMock.ReturningForEveryTicker(Day(2024, 1, 1, 100m));
        var sut = new CurrentPerformanceCalculator(downloader.Object);

        await sut.Invoke();

        foreach (var ticker in Constants.CurrentPerformanceTickers.Distinct())
        {
            downloader.Verify(d => d.GetByDateAndTicker(new DateTime(1996, 1, 1), DateTime.Today, ticker),
                Times.Exactly(Constants.CurrentPerformanceTickers.Count(t => t == ticker)));
        }
    }
}

public class GivenThePriceDroppedAfterItsPeak
{
    [Fact]
    public async Task ShouldReturnTodaysValueThePeakAndTheLowestValueSinceThePeak()
    {
        var sut = new CurrentPerformanceCalculator(StockHistoryDownloaderMock.ReturningForEveryTicker(
            Day(2024, 1, 4, 90m),
            Day(2024, 1, 1, 80m),
            Day(2024, 1, 2, 120m),
            Day(2024, 1, 3, 70m)).Object);

        var performance = (await sut.Invoke()).First();

        performance.TodaysValue.Should().Be(90m);
        performance.PeakValue.Should().Be(120m);
        performance.LowestValueInCurrentCycle.Should().Be(70m);
    }

    [Fact]
    public async Task ShouldIgnoreDropsBeforeThePeak()
    {
        var sut = new CurrentPerformanceCalculator(StockHistoryDownloaderMock.ReturningForEveryTicker(
            Day(2024, 1, 1, 100m),
            Day(2024, 1, 2, 50m),
            Day(2024, 1, 3, 120m),
            Day(2024, 1, 4, 110m)).Object);

        var performance = (await sut.Invoke()).First();

        performance.LowestValueInCurrentCycle.Should().Be(110m);
    }

    [Fact]
    public async Task ShouldMeasureFromTheMostRecentPeakWhenThePeakWasReachedTwice()
    {
        var sut = new CurrentPerformanceCalculator(StockHistoryDownloaderMock.ReturningForEveryTicker(
            Day(2024, 1, 1, 100m),
            Day(2024, 1, 2, 80m),
            Day(2024, 1, 3, 100m),
            Day(2024, 1, 4, 90m)).Object);

        var performance = (await sut.Invoke()).First();

        performance.PeakValue.Should().Be(100m);
        performance.LowestValueInCurrentCycle.Should().Be(90m);
    }

    [Fact]
    public async Task ShouldRoundTheValuesToTwoDecimals()
    {
        var sut = new CurrentPerformanceCalculator(StockHistoryDownloaderMock.ReturningForEveryTicker(
            Day(2024, 1, 1, 120.456m),
            Day(2024, 1, 2, 70.123m),
            Day(2024, 1, 3, 90.999m)).Object);

        var performance = (await sut.Invoke()).First();

        performance.TodaysValue.Should().Be(91.00m);
        performance.PeakValue.Should().Be(120.46m);
        performance.LowestValueInCurrentCycle.Should().Be(70.12m);
    }
}

public class GivenTodayIsThePeak
{
    [Fact]
    public async Task ShouldReturnZeroAsTheLowestValueInTheCurrentCycle()
    {
        var sut = new CurrentPerformanceCalculator(StockHistoryDownloaderMock.ReturningForEveryTicker(
            Day(2024, 1, 1, 100m),
            Day(2024, 1, 2, 80m),
            Day(2024, 1, 3, 130m)).Object);

        var performance = (await sut.Invoke()).First();

        performance.TodaysValue.Should().Be(130m);
        performance.PeakValue.Should().Be(130m);
        performance.LowestValueInCurrentCycle.Should().Be(0m);
    }
}

public class GivenATickerWithoutStockHistory
{
    [Fact]
    public async Task ShouldReturnThatTickerWithoutValuesAndCarryOnWithTheOthers()
    {
        var sut = new CurrentPerformanceCalculator(StockHistoryDownloaderMock.Returning("AAPL", Day(2024, 1, 1, 100m)).Object);

        var performances = await sut.Invoke();

        performances.Select(p => p.Ticker).Should().Equal(Constants.CurrentPerformanceTickers);
        var withoutHistory = performances.First(p => p.Ticker == "MSFT");
        withoutHistory.TodaysValue.Should().BeNull();
        withoutHistory.PeakValue.Should().BeNull();
        withoutHistory.LowestValueInCurrentCycle.Should().BeNull();
        performances.First(p => p.Ticker == "AAPL").TodaysValue.Should().Be(100m);
    }
}

public class GivenTheDownloadFailsForATicker
{
    [Fact]
    public async Task ShouldReturnThatTickerWithoutValuesAndCarryOnWithTheOthers()
    {
        var downloader = StockHistoryDownloaderMock.ReturningForEveryTicker(Day(2024, 1, 1, 100m));
        downloader.Setup(d => d.GetByDateAndTicker(It.IsAny<DateTime>(), It.IsAny<DateTime>(), "AAPL"))
            .ThrowsAsync(new InvalidOperationException("Service unavailable"));
        var sut = new CurrentPerformanceCalculator(downloader.Object);

        var performances = await sut.Invoke();

        performances.Select(p => p.Ticker).Should().Equal(Constants.CurrentPerformanceTickers);
        var failed = performances.First(p => p.Ticker == "AAPL");
        failed.TodaysValue.Should().BeNull();
        failed.PeakValue.Should().BeNull();
        failed.LowestValueInCurrentCycle.Should().BeNull();
        performances.First(p => p.Ticker == "MSFT").TodaysValue.Should().Be(100m);
    }
}
