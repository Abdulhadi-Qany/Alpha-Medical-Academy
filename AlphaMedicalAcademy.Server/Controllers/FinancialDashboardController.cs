using AlphaMedicalAcademy.Server.Services.Financial;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/financial/dashboard")]
[Authorize(Policy = "finance.view")]
public sealed class FinancialDashboardController(FinancialDashboardService dashboard) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var data = await dashboard.GetDashboardAsync(from, to, cancellationToken);
        return Ok(data);
    }
}