using System.Text.Json;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Payments;

public sealed record CreateOrderResult(PaymentOrder Order, PricingResult Pricing);

public sealed record InitiatePaymentResult(PaymentTransaction Transaction, PaymentIntentResult Intent);

public sealed class PaymentProcessingService(
    ApplicationDbContext dbContext,
    PricingService pricingService,
    PaymentGatewayFactory gatewayFactory,
    IOptions<PaymentOptions> options,
    Services.Subscriptions.IPaymentIntegration paymentIntegration,
    Services.Promotions.DiscountService discountService,
    INotificationService? notifications = null)
{
    private readonly PaymentOptions _options = options.Value;

    public Task<CreateOrderResult> CreateOrderAsync(
        Guid studentId,
        IReadOnlyList<PricingItemRequest> items,
        PaymentMethod method,
        bool termsAccepted,
        CancellationToken cancellationToken)
        => CreateOrderAsync(studentId, items, method, termsAccepted, null, null, cancellationToken);

    public async Task<CreateOrderResult> CreateOrderAsync(
        Guid studentId,
        IReadOnlyList<PricingItemRequest> items,
        PaymentMethod method,
        bool termsAccepted,
        string? couponCode,
        Guid? campaignId,
        CancellationToken cancellationToken)
    {
        if (!termsAccepted) throw new InvalidOperationException("Terms must be accepted before checkout.");

        var pricing = await pricingService.PriceAsync(items, cancellationToken);
        var discount = await discountService.EvaluateAsync(
            new Services.Promotions.DiscountRequest(studentId, items, couponCode, campaignId), cancellationToken);

        var totalDiscount = pricing.Discount + discount.Discount;
        var taxable = Math.Max(0m, pricing.Subtotal - totalDiscount);
        var tax = Math.Round(taxable * _options.TaxRatePercent / 100m, 2);
        var total = Math.Round(taxable + tax, 2);

        var order = new PaymentOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-{Guid.NewGuid():N}",
            StudentUserId = studentId,
            Currency = pricing.Currency,
            SubtotalAmount = pricing.Subtotal,
            DiscountAmount = totalDiscount,
            TaxAmount = tax,
            TotalAmount = total,
            PaymentMethod = method,
            TermsAccepted = termsAccepted,
            Status = OrderStatus.Pending,
            CouponId = discount.CouponId,
            CampaignId = discount.CampaignId
        };
        foreach (var item in pricing.Items)
        {
            order.Items.Add(new PaymentOrderItem
            {
                Id = Guid.NewGuid(),
                ItemType = item.ItemType,
                CourseId = item.CourseId,
                MembershipPlanId = item.MembershipPlanId,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                LineTotal = item.LineTotal,
                CouponId = discount.CouponId,
                CampaignId = discount.CampaignId
            });
        }
        dbContext.PaymentOrders.Add(order);

        await dbContext.SaveChangesAsync(cancellationToken);
        return new CreateOrderResult(order, pricing);
    }

    public async Task<PaymentOrder?> GetOrderAsync(Guid orderId, Guid studentId, CancellationToken cancellationToken)
        => await dbContext.PaymentOrders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.StudentUserId == studentId, cancellationToken);

    public async Task<InitiatePaymentResult> InitiatePaymentAsync(
        Guid orderId,
        Guid studentId,
        string? provider,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.PaymentOrders
            .Include(o => o.Transactions)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.StudentUserId == studentId, cancellationToken)
            ?? throw new InvalidOperationException("Order not found.");

        if (order.Status != OrderStatus.Pending)
            throw new InvalidOperationException("This order has already been processed.");

        var gateway = gatewayFactory.Resolve(provider);
        if (!gateway.IsConfigured)
            throw new PaymentProviderNotConfiguredException(gateway.Name);

        var customerEmail = await dbContext.Users
            .Where(u => u.Id == studentId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

        idempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.NewGuid().ToString("N") : idempotencyKey.Trim();

        // Duplicate prevention: an existing transaction with the same provider + key is returned unchanged.
        var existing = await dbContext.PaymentTransactions
            .FirstOrDefaultAsync(t => t.Provider == gateway.Name && t.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            var existingIntent = new PaymentIntentResult(gateway.Name, existing.ProviderReference, existing.Status, null, null, false);
            return new InitiatePaymentResult(existing, existingIntent);
        }

        var intent = await gateway.CreateIntentAsync(new PaymentIntentRequest(
            order.Id, order.OrderNumber, order.TotalAmount, order.Currency, idempotencyKey, null, customerEmail), cancellationToken);

        var transaction = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            TransactionNumber = $"TXN-{Guid.NewGuid():N}",
            Provider = gateway.Name,
            ProviderReference = intent.ProviderReference,
            Amount = order.TotalAmount,
            Currency = order.Currency,
            Status = intent.Status,
            IdempotencyKey = idempotencyKey,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.PaymentTransactions.Add(transaction);
        order.ProviderName = gateway.Name;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new InitiatePaymentResult(transaction, intent);
    }

    // Processes a signed webhook. Returns false when the signature is invalid.
    public async Task<bool> HandleWebhookAsync(
        string provider,
        string rawPayload,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken)
    {
        var gateway = gatewayFactory.Resolve(provider);
        var verification = await gateway.VerifyWebhookAsync(rawPayload, headers, cancellationToken);
        if (!verification.IsValid)
            return false;

        var eventId = verification.EventId ?? Guid.NewGuid().ToString("N");
        var eventType = verification.EventType;

        // Idempotency: a redelivered event is applied at most once.
        var alreadyProcessed = await dbContext.PaymentWebhookEvents
            .AnyAsync(e => e.Provider == gateway.Name && e.EventId == eventId, cancellationToken);
        if (alreadyProcessed) return true;

        var webhookEvent = new PaymentWebhookEvent
        {
            Id = Guid.NewGuid(),
            Provider = gateway.Name,
            EventId = eventId,
            EventType = eventType ?? "unknown",
            PayloadHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawPayload)))
        };
        dbContext.PaymentWebhookEvents.Add(webhookEvent);

        PaymentTransaction? transaction = null;
        try
        {
            using var document = JsonDocument.Parse(rawPayload);
            var root = document.RootElement;
            var orderNumber = GetString(root, "orderNumber", "order_number", "user_id");
            var providerReference = GetString(root, "providerReference", "provider_reference", "session_id", "transaction_id", "id");
            // HesabPay reports a boolean success flag; Stripe/PayPal report a status string. Prefer the explicit flag.
            PaymentStatus status;
            if (TryGetBool(root, "success", out var successFlag))
                status = successFlag ? PaymentStatus.Succeeded : PaymentStatus.Failed;
            else
                status = MapStatus(GetString(root, "status", "result"));

            var query = dbContext.PaymentTransactions.Include(t => t.Order).AsQueryable();
            transaction = await query.FirstOrDefaultAsync(t =>
                (orderNumber != null && t.Order.OrderNumber == orderNumber)
                || (providerReference != null && t.ProviderReference == providerReference), cancellationToken);

            if (transaction is not null)
            {
                // Never trust the amount from the payload; the order total is authoritative.
                await ApplyStatusAsync(transaction, status, GetString(root, "failureReason", "failure_reason", "reason"), cancellationToken);
            }
            webhookEvent.ProcessedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (JsonException)
        {
            webhookEvent.ProcessedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    // Manual verification by an administrator (bank transfer / cash), never a frontend success message.
    public async Task<PaymentTransaction> ConfirmManualAsync(Guid transactionId, Guid adminUserId, CancellationToken cancellationToken)
    {
        var transaction = await dbContext.PaymentTransactions.Include(t => t.Order)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken)
            ?? throw new InvalidOperationException("Transaction not found.");

        await ApplyStatusAsync(transaction, PaymentStatus.Succeeded, null, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return transaction;
    }

    public async Task<PaymentRefund> RefundAsync(Guid transactionId, decimal? amount, string? reason, Guid adminUserId, CancellationToken cancellationToken)
    {
        var transaction = await dbContext.PaymentTransactions.Include(t => t.Order).Include(t => t.Refunds)
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken)
            ?? throw new InvalidOperationException("Transaction not found.");
        if (transaction.Status != PaymentStatus.Succeeded && transaction.Status != PaymentStatus.PartiallyRefunded)
            throw new InvalidOperationException("Only succeeded transactions can be refunded.");

        var outstanding = Math.Round(transaction.Amount - transaction.RefundedAmount, 2);
        var refundAmount = Math.Round(amount ?? outstanding, 2);
        if (refundAmount <= 0 || refundAmount > outstanding)
            throw new InvalidOperationException($"Refund amount must be between 0 and {outstanding}.");

        var refund = new PaymentRefund
        {
            Id = Guid.NewGuid(),
            TransactionId = transaction.Id,
            Amount = refundAmount,
            Currency = transaction.Currency,
            Reason = reason,
            Status = PaymentRefundStatus.Succeeded,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ProcessedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.PaymentRefunds.Add(refund);

        transaction.RefundedAmount = Math.Round(transaction.RefundedAmount + refundAmount, 2);
        var fullyRefunded = transaction.RefundedAmount >= transaction.Amount;
        transaction.Status = fullyRefunded ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
        transaction.UpdatedAtUtc = DateTimeOffset.UtcNow;

        transaction.Order.Status = fullyRefunded ? OrderStatus.Refunded : OrderStatus.PartiallyRefunded;
        await dbContext.SaveChangesAsync(cancellationToken);
        return refund;
    }

    private async Task ApplyStatusAsync(PaymentTransaction transaction, PaymentStatus status, string? failureReason, CancellationToken cancellationToken)
    {
        transaction.Status = status;
        transaction.UpdatedAtUtc = DateTimeOffset.UtcNow;
        if (status == PaymentStatus.Succeeded)
        {
            transaction.SucceededAtUtc ??= DateTimeOffset.UtcNow;
            transaction.Order.Status = OrderStatus.Completed;
            transaction.Order.PaidAtUtc ??= DateTimeOffset.UtcNow;
            await GrantEntitlementAsync(transaction.Order, cancellationToken);

            if (transaction.Order.CouponId is Guid couponId
                && !await dbContext.CouponRedemptions.AnyAsync(
                    redemption => redemption.CouponId == couponId
                        && redemption.OrderId == transaction.Order.Id,
                    cancellationToken))
            {
                await discountService.RecordRedemptionAsync(
                    couponId,
                    transaction.Order.StudentUserId,
                    transaction.Order.Id,
                    transaction.Order.DiscountAmount,
                    transaction.Order.Currency,
                    cancellationToken);
            }

            if (notifications is not null)
            {
                await notifications.NotifyAsync(transaction.Order.StudentUserId, NotificationCategory.Payment,
                    "Payment received",
                    $"We received your payment of {transaction.Amount:0.##} {transaction.Currency}. Thank you!",
                    link: "/student/payments", type: "Payment", dedupeKey: $"payment:{transaction.TransactionNumber}",
                    emailTemplateKey: "payment-receipt", cancellationToken: cancellationToken);
            }
        }
        else if (status == PaymentStatus.Failed)
        {
            transaction.FailureReason = failureReason;
            transaction.Order.FailureReason = failureReason;
            if (transaction.Order.SubscriptionId is not null)
                await paymentIntegration.RecordPaymentFailureAsync(transaction.Order, failureReason, cancellationToken);
        }
        else if (status == PaymentStatus.Cancelled)
        {
            transaction.Order.Status = OrderStatus.Cancelled;
        }
    }

    // Grants course access and memberships only after a verified successful payment (or scholarship/institutional entitlement).
    private async Task GrantEntitlementAsync(PaymentOrder order, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var courseItems = await dbContext.PaymentOrderItems.AsNoTracking()
            .Where(i => i.OrderId == order.Id && i.CourseId != null)
            .ToListAsync(cancellationToken);
        foreach (var item in courseItems)
        {
            var courseId = item.CourseId!.Value;
            var exists = await dbContext.Enrollments.AnyAsync(
                e => e.StudentUserId == order.StudentUserId && e.CourseId == courseId, cancellationToken);
            if (exists) continue;

            var course = await dbContext.Courses.AsNoTracking()
                .SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);

            var method = item.ItemType switch
            {
                OrderItemType.Scholarship => EnrollmentMethod.Scholarship,
                OrderItemType.Institutional => EnrollmentMethod.InstitutionSponsored,
                _ => EnrollmentMethod.Paid
            };
            dbContext.Enrollments.Add(new Enrollment
            {
                Id = Guid.NewGuid(),
                StudentUserId = order.StudentUserId,
                CourseId = courseId,
                Status = EnrollmentStatus.Active,
                Method = method,
                AmountPaid = item.LineTotal,
                Currency = order.Currency,
                EnrolledAtUtc = now,
                ActivatedAtUtc = now,
                CourseVersion = course?.Version ?? "1.0",
                TermsAccepted = order.TermsAccepted,
                TermsAcceptedAtUtc = order.TermsAccepted ? now : null,
                TransactionReference = order.OrderNumber
            });
        }

        // Subscriptions are the authoritative lifecycle record: activation/extension is delegated so
        // entitlements, invoices, and the UserMembership pointer stay consistent.
        if (order.SubscriptionId is not null)
        {
            await paymentIntegration.ActivateFromOrderAsync(order, cancellationToken);
        }
        else
        {
            // Legacy path: a membership order created before subscriptions existed.
            var membershipItems = await dbContext.PaymentOrderItems.AsNoTracking()
                .Where(i => i.OrderId == order.Id
                    && (i.ItemType == OrderItemType.Membership || i.ItemType == OrderItemType.Subscription)
                    && i.MembershipPlanId != null)
                .ToListAsync(cancellationToken);
            foreach (var item in membershipItems)
            {
                var planId = item.MembershipPlanId!.Value;
                var existing = await dbContext.UserMemberships
                    .FirstOrDefaultAsync(m => m.StudentUserId == order.StudentUserId, cancellationToken);
                if (existing is null)
                {
                    dbContext.UserMemberships.Add(new UserMembership
                    {
                        Id = Guid.NewGuid(),
                        StudentUserId = order.StudentUserId,
                        MembershipPlanId = planId,
                        Status = MembershipStatus.Active,
                        Price = item.LineTotal,
                        Currency = order.Currency,
                        StartedAtUtc = now,
                        ExpiresAtUtc = now.AddMonths(1)
                    });
                }
                else if (existing.MembershipPlanId != planId)
                {
                    existing.MembershipPlanId = planId;
                    existing.Price = item.LineTotal;
                    existing.Currency = order.Currency;
                    existing.StartedAtUtc = now;
                    existing.ExpiresAtUtc = now.AddMonths(1);
                    existing.Status = MembershipStatus.Active;
                }
                else
                {
                    existing.ExpiresAtUtc = (existing.ExpiresAtUtc ?? now).AddMonths(1);
                    existing.Status = MembershipStatus.Active;
                }
            }
        }
    }

    private static PaymentStatus MapStatus(string? status) => status?.Trim().ToLowerInvariant() switch
    {
        "succeeded" or "success" or "paid" or "completed" => PaymentStatus.Succeeded,
        "failed" or "failure" => PaymentStatus.Failed,
        "cancelled" or "canceled" => PaymentStatus.Cancelled,
        "refunded" => PaymentStatus.Refunded,
        "partially_refunded" or "partially-refunded" => PaymentStatus.PartiallyRefunded,
        "processing" => PaymentStatus.Processing,
        _ => PaymentStatus.Pending
    };

    private static string? GetString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
            if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                return value.GetString();
        return null;
    }

    private static bool TryGetBool(JsonElement root, string name, out bool value)
    {
        value = false;
        if (!root.TryGetProperty(name, out var element)) return false;
        if (element.ValueKind == JsonValueKind.True) { value = true; return true; }
        if (element.ValueKind == JsonValueKind.False) { value = false; return true; }
        return false;
    }
}