using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shares.Domain.Usecases;

namespace Shares.WebService.Controllers;

[ApiController]
[Route("Profit-Last-Four-Quarters")]
public class ProfitController(ProfitCalculator profitCalculator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetProfitOverLastFourQuarters()
    {
        var profits = await profitCalculator.GetAll();

        return Ok(profits);
    }
}
