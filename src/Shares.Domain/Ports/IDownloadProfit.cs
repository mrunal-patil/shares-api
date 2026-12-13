using System.Collections.Generic;
using System.Threading.Tasks;
using Shares.Domain.Entities;

namespace Shares.Domain.Ports;

public interface IDownloadProfit
{
    Task<IReadOnlyCollection<QuarterlyProfit>> GetLastQuarters(string ticker);
}
