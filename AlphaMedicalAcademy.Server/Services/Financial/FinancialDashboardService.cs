using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Financial;

public sealed class FinancialDashboardService(ApplicationDbContext dbContext)
{
    public async Task<FinancialDashboardData> GetDashboardAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var fromDate = from ?? DateTimeOffset.UtcNow.AddMonths(-1);
        var toDate = to ?? DateTimeOffset.UtcNow;

        var ordersQuery = dbContext.PaymentOrders
            .Where(o => o.CreatedAtUtc >= fromDate && o.CreatedAtUtc <= toDate);

        var transactionsQuery = dbContext.PaymentTransactions
            .Where(t => t.CreatedAtUtc >= fromDate && t.CreatedAtUtc <= toDate);

        var invoicesQuery = dbContext.Invoices
            .Where(i => i.InvoiceDateUtc >= fromDate && i.InvoiceDateUtc <= toDate);

        var refundsQuery = dbContext.Refunds
            .Where(r => r.RequestedAtUtc >= fromDate && r.RequestedAtUtc <= toDate);

        var totalRevenue = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed)
            .SumAsync(o => o.TotalAmount, cancellationToken);

        var grossSales = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed)
            .SumAsync(o => o.SubtotalAmount + o.DiscountAmount, cancellationToken);

        var netRevenue = totalRevenue - await refundsQuery
            .Where(r => r.Status == RefundStatus.Processed)
            .SumAsync(r => r.Amount, cancellationToken);

        var totalRefunds = await refundsQuery
            .Where(r => r.Status == RefundStatus.Processed)
            .SumAsync(r => r.Amount, cancellationToken);

        var pendingPayments = await ordersQuery
            .Where(o => o.Status == OrderStatus.Pending)
            .SumAsync(o => o.TotalAmount, cancellationToken);

        var failedPayments = await ordersQuery
            .Where(o => o.Status == OrderStatus.Cancelled || o.Status == OrderStatus.Refunded)
            .CountAsync(cancellationToken);

        var courseRevenue = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed && o.Items.Any(i => i.ItemType == OrderItemType.Course))
            .SumAsync(o => o.TotalAmount, cancellationToken);

        var subscriptionRevenue = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed && o.Items.Any(i => i.ItemType == OrderItemType.Subscription || i.ItemType == OrderItemType.Membership))
            .SumAsync(o => o.TotalAmount, cancellationToken);

        var institutionalRevenue = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed && o.Items.Any(i => i.ItemType == OrderItemType.Institutional))
            .SumAsync(o => o.TotalAmount, cancellationToken);

        var revenueByDay = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed)
            .GroupBy(o => o.CreatedAtUtc.Date)
            .Select(g => new DailyRevenue(g.Key, g.Sum(o => o.TotalAmount)))
            .OrderBy(d => d.Date)
            .ToListAsync(cancellationToken);

        var revenueByPaymentMethod = await transactionsQuery
            .Where(t => t.Status == PaymentStatus.Succeeded)
            .GroupBy(t => t.Provider)
            .Select(g => new PaymentMethodRevenue(g.Key, g.Sum(t => t.Amount)))
            .ToListAsync(cancellationToken);

        var topCourses = await dbContext.PaymentOrderItems
            .Where(i => i.Order.Status == OrderStatus.Completed && i.Order.CreatedAtUtc >= fromDate && i.Order.CreatedAtUtc <= toDate && i.ItemType == OrderItemType.Course && i.CourseId.HasValue)
            .GroupBy(i => i.CourseId!.Value)
            .Select(g => new TopCourseRevenue(g.Key, g.First().Description, g.Sum(i => i.LineTotal), g.Count()))
            .OrderByDescending(c => c.Revenue)
            .Take(10)
            .ToListAsync(cancellationToken);

        return new FinancialDashboardData(
            fromDate,
            toDate,
            totalRevenue,
            grossSales,
            netRevenue,
            totalRefunds,
            pendingPayments,
            failedPayments,
            courseRevenue,
            subscriptionRevenue,
            institutionalRevenue,
            revenueByDay,
            revenueByPaymentMethod,
            topCourses);
    }
}

public sealed record FinancialDashboardData(
    DateTimeOffset FromDate,
    DateTimeOffset ToDate,
    decimal TotalRevenue,
    decimal GrossSales,
    decimal NetRevenue,
    decimal TotalRefunds,
    decimal PendingPayments,
    int FailedPaymentsCount,
    decimal CourseRevenue,
    decimal SubscriptionRevenue,
    decimal InstitutionalRevenue,
    List<DailyRevenue> RevenueByDay,
    List<PaymentMethodRevenue> RevenueByPaymentMethod,
    List<TopCourseRevenue> TopCourses);

public sealed record DailyRevenue(DateTime Date, decimal Revenue);
public sealed record PaymentMethodRevenue(string Provider, decimal Revenue);
public sealed record TopCourseRevenue(Guid CourseId, string CourseTitle, decimal Revenue, int Count);