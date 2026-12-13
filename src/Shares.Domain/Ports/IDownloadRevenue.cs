using System.Collections.Generic;
using System.Threading.Tasks;
using Shares.Domain.Entities;

namespace Shares.Domain.Ports;

public interface IDownloadRevenue
{
    Task<IReadOnlyCollection<QuarterlyRevenue>> GetLastQuarters(string ticker);
}