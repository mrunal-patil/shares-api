using Shares.Domain.Ports;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shares.Domain.Entities;

namespace Shares.Domain.Usecases
{
    public class GetCycles
    {
        private readonly IDownloadStockHistory _downloadStockHistory;
        public GetCycles(IDownloadStockHistory downloadStockHistory)
        {
            _downloadStockHistory = downloadStockHistory;
        }

        public async Task<IReadOnlyCollection<Cycle>> Invoke(DateTime startDate, DateTime endDate, string ticker)
        {
            var stockHistory = await _downloadStockHistory.GetByDateAndTicker(startDate, endDate, ticker);
            var cycles = new List<Cycle>();

            var orderedStockHistory = stockHistory.OrderBy(s => s.Date).ToList();
            
            for (int i = 0; i < orderedStockHistory.Count - 1; i++)
            {
                if (orderedStockHistory[i].ClosingPrice <= orderedStockHistory[i + 1].ClosingPrice)
                    continue;

                var startCycle = orderedStockHistory[i];
                var endOfCycleIndex = orderedStockHistory.FindIndex(i + 1, s => s.ClosingPrice >= startCycle.ClosingPrice);

                // The price has not recovered yet: the cycle is still ongoing, so it runs until the last day.
                if (endOfCycleIndex == -1)
                {
                    cycles.Add(new Cycle(orderedStockHistory.GetRange(i, orderedStockHistory.Count - i), default, default));
                    break;
                }

                cycles.Add(new Cycle(orderedStockHistory.GetRange(i, endOfCycleIndex - i + 1), default, default));

                // Continue from the recovery day, as the next drop can start on that same day.
                i = endOfCycleIndex - 1;
            }

            return cycles;
        }
    }
}
