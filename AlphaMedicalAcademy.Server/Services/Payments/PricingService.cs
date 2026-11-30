using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Payments;

public sealed record PricingItemRequest(OrderItemType ItemType, Guid? CourseId, Guid? MembershipPlanId, int Quantity = 1);

public sealed record PricedItem(
    OrderItemType ItemType,
    Guid? CourseId,
    Guid? MembershipPlanId,
    string Description,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountAmount,
    decimal LineTotal);

public sealed record PricingResult(
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Tax,
    decimal Total,
    IReadOnlyList<PricedItem> Items);

public sealed class PricingService(ApplicationDbContext dbContext, IOptions<PaymentOptions> options)
{
    private readonly PaymentOptions _options = options.Value;

    // Recomputes every price from the database. Client-supplied amounts are never trusted.
    public async Task<PricingResult> PriceAsync(IReadOnlyList<PricingItemRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count == 0) throw new InvalidOperationException("An order must contain at least one item.");

        var priced = new List<PricedItem>();
        foreach (var request in requests)
        {
            var quantity = request.Quantity is < 1 or > 10 ? 1 : request.Quantity;
            switch (request.ItemType)
            {
                case OrderItemType.Course:
                {
                    var course = await dbContext.Courses.AsNoTracking()
                        .FirstOrDefaultAsync(c => c.Id == request.CourseId && c.Status == CourseStatus.Published, cancellationToken)
                        ?? throw new InvalidOperationException("A selected course is unavailable.");
                    var original = course.Price;
                    var payable = course.DiscountPrice ?? course.Price;
                    var line = Math.Round(payable * quantity, 2);
                    var lineDiscount = Math.Round(Math.Max(0, original - payable) * quantity, 2);
                    priced.Add(new PricedItem(OrderItemType.Course, course.Id, null, course.Title, quantity, original, lineDiscount, line));
                    break;
                }
                case OrderItemType.Membership:
                case OrderItemType.Subscription:
                {
                    var plan = await dbContext.MembershipPlans.AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Id == request.MembershipPlanId && p.IsActive, cancellationToken)
                        ?? throw new InvalidOperationException("A selected membership plan is unavailable.");
                    var unit = plan.MonthlyPrice;
                    var line = Math.Round(unit * quantity, 2);
                    priced.Add(new PricedItem(request.ItemType, null, plan.Id, $"{plan.Name} (monthly)", quantity, unit, 0m, line));
                    break;
                }
                case OrderItemType.Institutional:
                    priced.Add(new PricedItem(OrderItemType.Institutional, request.CourseId, null, "Institutional purchase", quantity, 0m, 0m, 0m));
                    break;
                case OrderItemType.Scholarship:
                    priced.Add(new PricedItem(OrderItemType.Scholarship, request.CourseId, null, "Scholarship-covered course", quantity, 0m, 0m, 0m));
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported item type '{request.ItemType}'.");
            }
        }

        var subtotal = Math.Round(priced.Sum(i => i.UnitPrice * i.Quantity), 2);
        var discount = Math.Round(priced.Sum(i => i.DiscountAmount), 2);
        var taxable = Math.Max(0m, subtotal - discount);
        var tax = Math.Round(taxable * _options.TaxRatePercent / 100m, 2);
        var total = Math.Round(taxable + tax, 2);
        var currency = string.IsNullOrWhiteSpace(_options.DefaultCurrency) ? "USD" : _options.DefaultCurrency;

        return new PricingResult(currency, subtotal, discount, tax, total, priced);
    }
}