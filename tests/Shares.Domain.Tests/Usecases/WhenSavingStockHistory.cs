using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using Moq;
using Shares.Domain.Usecases;
using Xunit;
using static Shares.Domain.Tests.Helpers.StockHistoryBuilder;
using StockHistoryDownloaderMock = Shares.Domain.Tests.Helpers.StockHistoryDownloaderMock;

// Use case: SaveStockHistory
namespace WhenSavingStockHistory;

public class GivenAStartDateEndDateAndTicker
{
    [Fact]
    public async Task ShouldDownloadTheStockHistoryForThem()
    {
        var downloader = StockHistoryDownloaderMock.Returning("AAPL");
        var sut = new SaveStockHistory(downloader.Object);

        await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        downloader.Verify(d => d.GetByDateAndTicker(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL"), Times.Once);
    }

    [Fact]
    public async Task ShouldReturnTheDownloadedStockHistory()
    {
        var history = new[] { Day(2024, 1, 1, 100m), Day(2024, 1, 2, 101m) };
        var sut = new SaveStockHistory(StockHistoryDownloaderMock.Returning("AAPL", history).Object);

        var result = await sut.Invoke(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), "AAPL");

        result.Should().BeSameAs(history);
    }
}
