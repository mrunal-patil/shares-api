using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shares.Domain.Usecases;

namespace Shares.WebService.Controllers;

[ApiController]
public class RevenueController(RevenueCalculator revenueCalculator) : ControllerBase
{
    [HttpGet("Revenue-Last-Four-Quarters")]
    public async Task<IActionResult> GetRevenueOverLastFourQuarters()
    {
        var matrix = await revenueCalculator.Get();

        return Ok(matrix);
    }
}
