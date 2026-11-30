using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/checkout")]
[Authorize]
public sealed class CheckoutController(PaymentProcessingService processingService) : ControllerBase
{
    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] CheckoutRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "At least one item is required." });

        var items = new List<PricingItemRequest>();
        foreach (var item in request.Items)
        {
            if (!Enum.TryParse<OrderItemType>(item.ItemType, ignoreCase: true, out var type))
                return BadRequest(new ProblemDetails { Status = 400, Title = $"Unknown item type '{item.ItemType}'." });
            items.Add(new PricingItemRequest(type, item.CourseId, item.MembershipPlanId, item.Quantity));
        }

        PaymentMethod method;
        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod ?? "Manual", ignoreCase: true, out method))
            method = PaymentMethod.Manual;

        try
        {
            var result = await processingService.CreateOrderAsync(studentId, items, method, request.TermsAccepted, request.CouponCode, request.CampaignId, cancellationToken);
            return Ok(ToOrderSummary(result.Order));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = ex.Message });
        }
    }

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var order = await processingService.GetOrderAsync(id, studentId, cancellationToken);
        return order is null ? NotFound() : Ok(ToOrderSummary(order));
    }

    [HttpPost("orders/{id:guid}/pay")]
    public async Task<IActionResult> Pay(Guid id, [FromBody] PayRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        try
        {
            var result = await processingService.InitiatePaymentAsync(id, studentId, request.Provider, request.IdempotencyKey ?? Guid.NewGuid().ToString("N"), cancellationToken);
            return Ok(new
            {
                transactionId = result.Transaction.Id,
                transactionNumber = result.Transaction.TransactionNumber,
                provider = result.Intent.Provider,
                providerReference = result.Intent.ProviderReference,
                status = result.Transaction.Status.ToString(),
                amount = result.Transaction.Amount,
                currency = result.Transaction.Currency,
                requiresAction = result.Intent.RequiresAction,
                checkoutUrl = result.Intent.CheckoutUrl,
                clientSecret = result.Intent.ClientSecret,
                instructions = result.Intent.Instructions
            });
        }
        catch (PaymentProviderNotConfiguredException ex)
        {
            return Conflict(new ProblemDetails { Status = 409, Title = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = ex.Message });
        }
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    private static object ToOrderSummary(PaymentOrder order) => new
    {
        order.Id,
        order.OrderNumber,
        order.Currency,
        order.SubtotalAmount,
        order.DiscountAmount,
        order.TaxAmount,
        order.TotalAmount,
        status = order.Status.ToString(),
        paymentMethod = order.PaymentMethod.ToString(),
        provider = order.ProviderName,
        couponId = order.CouponId,
        campaignId = order.CampaignId,
        scholarshipApplicationId = order.ScholarshipApplicationId,
        order.TermsAccepted,
        order.CreatedAtUtc,
        order.PaidAtUtc,
        items = order.Items.Select(i => new
        {
            i.ItemType,
            i.CourseId,
            i.MembershipPlanId,
            i.Description,
            i.Quantity,
            i.UnitPrice,
            i.DiscountAmount,
            i.LineTotal
        })
    };

    public sealed record CheckoutItemRequest(string ItemType, Guid? CourseId, Guid? MembershipPlanId, int Quantity = 1);
    public sealed record CheckoutRequest(List<CheckoutItemRequest> Items, string? PaymentMethod, bool TermsAccepted, string? CouponCode = null, Guid? CampaignId = null);
    public sealed record PayRequest(string? Provider, string? IdempotencyKey);
}