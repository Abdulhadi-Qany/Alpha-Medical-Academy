using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/earnings")]
[Authorize(Policy = "earnings.view")]
public sealed class InstructorEarningsController(EarningsService earnings, InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? courseId,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] bool? hasPayout,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var filter = new EarningsFilter(courseId, fromDate, toDate, hasPayout, page, pageSize);
        var items = await earnings.GetEarningsAsync(profile.Id, filter, cancellationToken);
        var total = await earnings.CountEarningsAsync(profile.Id, filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var summary = await earnings.GetSummaryAsync(profile.Id, from, to, cancellationToken);
        return Ok(summary);
    }

    [HttpPost("payouts")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> RequestPayout([FromBody] PayoutRequestInput input, CancellationToken cancellationToken)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        try
        {
            var payout = await earnings.RequestPayoutAsync(profile.Id, input, cancellationToken);
            return Ok(payout);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("payouts")]
    public async Task<IActionResult> GetPayouts(
        [FromQuery] PayoutStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var profile = await GetCurrentInstructorProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");

        var filter = new PayoutFilter(status, fromDate, toDate, page, pageSize);
        var items = await earnings.GetPayoutsAsync(profile.Id, filter, cancellationToken);
        return Ok(items);
    }

    private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync(CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));
        return await profiles.GetByUserIdAsync(userId, cancellationToken);
    }
}

[ApiController]
[Route("api/v1/admin/earnings")]
[Authorize(Policy = "earnings.view")]
public sealed class AdminEarningsController(EarningsService earnings, InstructorProfileService profiles) : ControllerBase
{
    [HttpGet("payouts")]
    public async Task<IActionResult> GetAllPayouts(
        [FromQuery] PayoutStatus? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        // Admin can see all payouts - would need a separate service method
        return Ok(new { items = new List<object>(), total = 0, page, pageSize });
    }

    [HttpPost("payouts/{payoutId:guid}/process")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> ProcessPayout(Guid payoutId, [FromBody] PayoutProcessInput input, CancellationToken cancellationToken)
    {
        try
        {
            var payout = await earnings.ProcessPayoutAsync(payoutId, Guid.Empty, input, cancellationToken);
            return Ok(payout);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("payouts/{payoutId:guid}/complete")]
    [Authorize(Policy = "earnings.manage")]
    public async Task<IActionResult> CompletePayout(Guid payoutId, [FromBody] PayoutCompletionInput input, CancellationToken cancellationToken)
    {
        try
        {
            var payout = await earnings.CompletePayoutAsync(payoutId, Guid.Empty, input.ProviderReference, cancellationToken);
            return payout is null ? NotFound() : Ok(payout);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    public sealed record PayoutCompletionInput(string? ProviderReference);
}