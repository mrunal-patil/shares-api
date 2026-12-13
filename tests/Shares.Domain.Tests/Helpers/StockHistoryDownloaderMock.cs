using System;
using System.Collections.Generic;
using Moq;
using Shares.Domain.Entities;
using Shares.Domain.Ports;

namespace Shares.Domain.Tests.Helpers;

public static class StockHistoryDownloaderMock
{
    /// <summary>
    /// Returns the given history for a ticker, and no history for any other ticker.
    /// </summary>
    public static Mock<IDownloadStockHistory> Returning(IDictionary<string, StockHistory[]> historyByTicker)
    {
        var mock = new Mock<IDownloadStockHistory>();
        mock.Setup(d => d.GetByDateAndTicker(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()))
            .ReturnsAsync((DateTime _, DateTime _, string ticker) =>
                historyByTicker.TryGetValue(ticker, out var history) ? history : Array.Empty<StockHistory>());
        return mock;
    }

    public static Mock<IDownloadStockHistory> Returning(string ticker, params StockHistory[] history) =>
        Returning(new Dictionary<string, StockHistory[]> { [ticker] = history });

    public static Mock<IDownloadStockHistory> ReturningForEveryTicker(params StockHistory[] history)
    {
        var mock = new Mock<IDownloadStockHistory>();
        mock.Setup(d => d.GetByDateAndTicker(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()))
            .ReturnsAsync(history);
        return mock;
    }

    public static Mock<IDownloadStockHistory> Throwing()
    {
        var mock = new Mock<IDownloadStockHistory>();
        mock.Setup(d => d.GetByDateAndTicker(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("No data for the time interval"));
        return mock;
    }
}
