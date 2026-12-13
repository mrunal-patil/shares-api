using System;
using System.Linq;
using AwesomeAssertions;
using Shares.Domain.Entities;
using Shares.Domain.Services;
using Xunit;

namespace WhenCreatingCycles;

public class GivenAPriceDropThatRecoversWithinThePercentageInterval
{
    [Fact]
    public void ShouldReturnTheCycleFromDropUntilRecovery()
    {
        var stockHistory = new[]
        {
            new StockHistory("AAPL", new DateTime(2024, 1, 1), 100m, 100m),
            new StockHistory("AAPL", new DateTime(2024, 1, 2), 90m, 85m),
            new StockHistory("AAPL", new DateTime(2024, 1, 3), 95m, 92m),
            new StockHistory("AAPL", new DateTime(2024, 1, 4), 101m, 99m),
        };
        var sut = new CyclesCreator();

        var cycles = sut.Create(stockHistory, new PercentageInterval(10, 20), A.YearInterval);

        var cycle = cycles.Should().ContainSingle().Subject;
        cycle.StartingPoint.Should().Be(100m);
        cycle.LowestPoint.Should().Be(85m);
        cycle.StockHistory.Last().Date.Should().Be(new DateTime(2024, 1, 4));
    }
}

public class GivenAPriceDropOutsideThePercentageInterval
{
    [Fact]
    public void ShouldReturnASingleEmptyCycle()
    {
        var stockHistory = new[]
        {
            new StockHistory("AAPL", new DateTime(2024, 1, 1), 100m, 100m),
            new StockHistory("AAPL", new DateTime(2024, 1, 2), 98m, 97m),
            new StockHistory("AAPL", new DateTime(2024, 1, 3), 101m, 99m),
        };
        var sut = new CyclesCreator();

        var cycles = sut.Create(stockHistory, new PercentageInterval(10, 20), A.YearInterval);

        cycles.Should().ContainSingle().Which.StockHistory.Should().BeNull();
    }
}

internal static class A
{
    public static YearInterval YearInterval => new(new DateTime(2024, 1, 1), new DateTime(2024, 12, 31));
}
