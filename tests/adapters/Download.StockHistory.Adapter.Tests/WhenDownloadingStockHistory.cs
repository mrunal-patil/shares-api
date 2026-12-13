using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AwesomeAssertions;
using Download.StockHistory.Adapter;
using Download.StockHistory.Adapter.Tests.Stubs;
using Xunit;

namespace WhenDownloadingStockHistory;

public class GivenTheApiReturnsDailyPrices
{
    private const string ChartResponse = """
        {
          "chart": {
            "result": [
              {
                "timestamp": [1704153600, 1704240000, 1704326400],
                "indicators": {
                  "quote": [
                    { "close": [185.64, null, 181.91], "low": [183.89, 182.00, 180.88] }
                  ]
                }
              }
            ]
          }
        }
        """;

    [Fact]
    public async Task ShouldReturnStockHistoryForDaysWithPrices()
    {
        var handler = new HttpMessageHandlerStub(HttpStatusCode.OK, ChartResponse);
        var sut = new StockHistoryDownloader(new HttpClient(handler) { BaseAddress = new Uri("https://finance.test/") });

        var stockHistory = await sut.GetByDateAndTicker(new DateTime(2024, 1, 1), new DateTime(2024, 1, 5), "aapl");

        stockHistory.Should().HaveCount(2);
        stockHistory.Should().AllSatisfy(s => s.Ticker.Should().Be("aapl"));
        stockHistory.Select(s => s.Date).Should().Equal(new DateTime(2024, 1, 2), new DateTime(2024, 1, 4));
        stockHistory.Select(s => s.ClosingPrice).Should().Equal(185.64m, 181.91m);
        stockHistory.Select(s => s.LowestPrice).Should().Equal(183.89m, 180.88m);
    }

    [Fact]
    public async Task ShouldRequestTheChartForTheUpperCasedTicker()
    {
        var handler = new HttpMessageHandlerStub(HttpStatusCode.OK, ChartResponse);
        var sut = new StockHistoryDownloader(new HttpClient(handler) { BaseAddress = new Uri("https://finance.test/") });

        await sut.GetByDateAndTicker(new DateTime(2024, 1, 1), new DateTime(2024, 1, 5), "aapl");

        handler.LastRequest.RequestUri!.AbsolutePath.Should().Be("/chart/AAPL");
        handler.LastRequest.RequestUri.Query.Should().Contain("interval=1d");
    }
}
