using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Payments;
using AlphaMedicalAcademy.Server.Services.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/coupons")]
[Authorize]
public sealed class CouponsController(DiscountService discountService) : ControllerBase
{
    // Previews a discount without creating an order or consuming a redemption.
    [HttpPost("validate")]
    public async Task<IActionResult> Validate([FromBody] ValidateRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "At least one item is required." });

        var items = new List<PricingItemRequest>();
        foreach (var item in request.Items)
        {
            if (!Enum.TryParse<OrderItemType>(item.ItemType, ignoreCase: true, out var type))
                return BadRequest(new ProblemDetails { Status = 400, Title = $"Unknown item type '{item.ItemType}'." });
            items.Add(new PricingItemRequest(type, item.CourseId, item.MembershipPlanId, item.Quantity));
        }

        try
        {
            var result = await discountService.EvaluateAsync(
                new DiscountRequest(userId, items, request.CouponCode, request.CampaignId), cancellationToken);
            return Ok(new
            {
                result.Currency,
                result.Subtotal,
                result.Discount,
                result.Tax,
                result.Total,
                result.CouponId,
                result.CouponCode,
                result.CampaignId,
                result.CampaignName,
                lines = result.Lines.Select(l => new { l.CourseId, l.MembershipPlanId, l.Description, l.Amount })
            });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private bool TryGetUserId(out Guid userId)
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record ValidateItem(string ItemType, Guid? CourseId, Guid? MembershipPlanId, int Quantity = 1);
    public sealed record ValidateRequest(List<ValidateItem> Items, string? CouponCode, Guid? CampaignId);
}