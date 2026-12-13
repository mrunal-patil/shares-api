using System;

namespace Shares.Domain.Entities
{
    public class CurrentPerformance
    {
        public CurrentPerformance(
            string ticker,
            decimal? todaysValue,
            decimal? peakValue,
            decimal? lowestValueInCurrentCycle)
        {
            Ticker = ticker;
            TodaysValue = Round(todaysValue);
            PeakValue = Round(peakValue);
            LowestValueInCurrentCycle = Round(lowestValueInCurrentCycle);
        }

        public string Ticker { get; }
        /// <summary>Empty when the ticker has no stock history.</summary>
        public decimal? TodaysValue { get; }
        /// <summary>Empty when the ticker has no stock history.</summary>
        public decimal? PeakValue { get; }
        /// <summary>Empty when the ticker has no stock history; 0 when today is the peak.</summary>
        public decimal? LowestValueInCurrentCycle { get; }

        private static decimal? Round(decimal? value) => value.HasValue ? Math.Round(value.Value, 2) : null;

        // public decimal DropInCurrentCycleToday => Math.Round(1 - TodaysValue / PeakValue, 2);
    }
}