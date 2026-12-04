using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shares.Domain.Usecases;

namespace Shares.WebService.Controllers;

[ApiController]
[Route("Revenue-Last-Four-Quarters")]
public class RevenueController(RevenueCalculator revenueCalculator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetRevenueOverLastFourQuarters()
    {
        var revenues = await revenueCalculator.GetAll();

        return Ok(revenues);
    }
}
