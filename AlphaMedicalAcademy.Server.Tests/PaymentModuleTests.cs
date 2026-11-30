using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Payments;
using AlphaMedicalAcademy.Server.Services.Promotions;
using AlphaMedicalAcademy.Server.Services.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class PaymentModuleTests
{
    private const string WebhookSecret = "whsec_test";

    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static PaymentOptions Options()
    {
        var options = new PaymentOptions
        {
            DefaultCurrency = "USD",
            TaxRatePercent = 0m,
            StripeWebhookSecret = WebhookSecret,
            ManualBankName = "Test Bank",
            ManualBankAccount = "12345678"
        };
        return options;
    }

    private static PaymentProcessingService BuildService(ApplicationDbContext db, PaymentOptions options, Func<HttpRequestMessage, HttpResponseMessage>? responder = null)
    {
        var ioptions = Microsoft.Extensions.Options.Options.Create(options);
        var foundation = Microsoft.Extensions.Options.Options.Create(new ApplicationFoundationOptions { ClientBaseUrl = "https://localhost:48840" });
        var httpFactory = new StubHttpClientFactory(responder ?? (_ => new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError)));
        var gateways = new List<IPaymentGateway>
        {
            new ManualPaymentGateway(ioptions),
            new StripePaymentGateway(ioptions),
            new PayPalPaymentGateway(ioptions),
            new HesabPayPaymentGateway(httpFactory, ioptions, foundation)
        };
        var factory = new PaymentGatewayFactory(gateways);
        var pricing = new PricingService(db, ioptions);
        var subscriptionOptions = Microsoft.Extensions.Options.Options.Create(new SubscriptionOptions());
        var subscriptionService = new SubscriptionService(db, new NoopEmailSender(), subscriptionOptions, ioptions);
        var discountService = new DiscountService(db, pricing, ioptions);
        return new PaymentProcessingService(db, pricing, factory, ioptions, subscriptionService, discountService);
    }

    private static (Guid StudentId, Guid CourseId) SeedCourse(ApplicationDbContext db, decimal price, decimal? discount = null)
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Ada", LastName = "Lovelace", Email = "ada@test.com", UserName = "ada" });
        db.Courses.Add(new Course { Id = courseId, Title = "Anatomy", Status = CourseStatus.Published, Price = price, DiscountPrice = discount, CertificateAvailable = true });
        return (studentId, courseId);
    }

    private static string Sign(string payload, string eventId)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(WebhookSecret));
        var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{payload}"))).ToLowerInvariant();
        return $"t={timestamp},v1={signature},eid={eventId}";
    }

    private static async Task<(PaymentOrder Order, PaymentTransaction Transaction)> SeedStripeTransaction(
        ApplicationDbContext db, PaymentProcessingService service, Guid studentId, Guid courseId)
    {
        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Course, courseId, null, 1) }, PaymentMethod.Card, true, CancellationToken.None);
        var transaction = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            OrderId = order.Order.Id,
            TransactionNumber = $"TXN-{Guid.NewGuid():N}",
            Provider = "Stripe",
            ProviderReference = "pi_test_123",
            Amount = order.Order.TotalAmount,
            Currency = order.Order.Currency,
            Status = PaymentStatus.Pending,
            IdempotencyKey = Guid.NewGuid().ToString("N")
        };
        db.PaymentTransactions.Add(transaction);
        await db.SaveChangesAsync();
        return (order.Order, transaction);
    }

    [TestMethod]
    public async Task ManualSuccess_GrantsCourseAccessOnlyAfterVerification()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m, 80m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());

        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Course, courseId, null, 1) }, PaymentMethod.Manual, true, CancellationToken.None);
        Assert.AreEqual(80m, order.Order.TotalAmount);
        Assert.AreEqual(20m, order.Order.DiscountAmount);
        Assert.AreEqual(0, await db.Enrollments.CountAsync());

        var payment = await service.InitiatePaymentAsync(order.Order.Id, studentId, "Manual", "key-1", CancellationToken.None);
        Assert.AreEqual(PaymentStatus.Pending, payment.Transaction.Status);
        Assert.AreEqual(0, await db.Enrollments.CountAsync());

        await service.ConfirmManualAsync(payment.Transaction.Id, Guid.NewGuid(), CancellationToken.None);

        var enrollment = await db.Enrollments.SingleAsync();
        Assert.AreEqual(courseId, enrollment.CourseId);
        Assert.AreEqual(EnrollmentMethod.Paid, enrollment.Method);
        Assert.AreEqual(80m, enrollment.AmountPaid);
        Assert.AreEqual(OrderStatus.Completed, (await db.PaymentOrders.SingleAsync()).Status);
    }

    [TestMethod]
    public async Task ServerSidePricing_IgnoresClientAmounts()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m, 80m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());

        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Course, courseId, null, 1) }, PaymentMethod.Manual, true, CancellationToken.None);

        Assert.AreEqual(100m, order.Pricing.Subtotal);
        Assert.AreEqual(20m, order.Pricing.Discount);
        Assert.AreEqual(80m, order.Order.TotalAmount);
    }

    [TestMethod]
    public async Task FailedPayment_DoesNotGrantAccess()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var (_, transaction) = await SeedStripeTransaction(db, service, studentId, courseId);

        var payload = "{\"orderNumber\":\"" + transaction.Order.OrderNumber + "\",\"providerReference\":\"pi_test_123\",\"status\":\"failed\",\"failureReason\":\"card_declined\"}";
        var ok = await service.HandleWebhookAsync("Stripe", payload, new Dictionary<string, string> { ["stripe-signature"] = Sign(payload, "evt_fail") }, CancellationToken.None);

        Assert.IsTrue(ok);
        Assert.AreEqual(PaymentStatus.Failed, (await db.PaymentTransactions.SingleAsync(t => t.Id == transaction.Id)).Status);
        Assert.AreEqual(0, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task CancelledPayment_MarksOrderCancelled()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var (order, transaction) = await SeedStripeTransaction(db, service, studentId, courseId);

        var payload = "{\"orderNumber\":\"" + order.OrderNumber + "\",\"status\":\"cancelled\"}";
        await service.HandleWebhookAsync("Stripe", payload, new Dictionary<string, string> { ["stripe-signature"] = Sign(payload, "evt_cancel") }, CancellationToken.None);

        Assert.AreEqual(PaymentStatus.Cancelled, (await db.PaymentTransactions.SingleAsync(t => t.Id == transaction.Id)).Status);
        Assert.AreEqual(OrderStatus.Cancelled, (await db.PaymentOrders.SingleAsync(o => o.Id == order.Id)).Status);
        Assert.AreEqual(0, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task DelayedPayment_SucceedsOnWebhook()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var (order, transaction) = await SeedStripeTransaction(db, service, studentId, courseId);
        Assert.AreEqual(PaymentStatus.Pending, (await db.PaymentTransactions.SingleAsync(t => t.Id == transaction.Id)).Status);

        var payload = "{\"orderNumber\":\"" + order.OrderNumber + "\",\"providerReference\":\"pi_test_123\",\"status\":\"succeeded\"}";
        await service.HandleWebhookAsync("Stripe", payload, new Dictionary<string, string> { ["stripe-signature"] = Sign(payload, "evt_delayed") }, CancellationToken.None);

        Assert.AreEqual(PaymentStatus.Succeeded, (await db.PaymentTransactions.SingleAsync(t => t.Id == transaction.Id)).Status);
        Assert.AreEqual(1, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task DuplicateWebhook_IsAppliedOnce()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var (order, _) = await SeedStripeTransaction(db, service, studentId, courseId);

        var payload = "{\"orderNumber\":\"" + order.OrderNumber + "\",\"providerReference\":\"pi_test_123\",\"status\":\"succeeded\"}";
        var headers = new Dictionary<string, string> { ["stripe-signature"] = Sign(payload, "evt_dup"), ["stripe-event-id"] = "evt_dup" };
        await service.HandleWebhookAsync("Stripe", payload, headers, CancellationToken.None);
        await service.HandleWebhookAsync("Stripe", payload, headers, CancellationToken.None);

        Assert.AreEqual(1, await db.PaymentWebhookEvents.CountAsync());
        Assert.AreEqual(1, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task DuplicatePaymentWithSameKey_ReturnsSameTransaction()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Course, courseId, null, 1) }, PaymentMethod.Manual, true, CancellationToken.None);

        var first = await service.InitiatePaymentAsync(order.Order.Id, studentId, "Manual", "same-key", CancellationToken.None);
        var second = await service.InitiatePaymentAsync(order.Order.Id, studentId, "Manual", "same-key", CancellationToken.None);

        Assert.AreEqual(first.Transaction.Id, second.Transaction.Id);
        Assert.AreEqual(1, await db.PaymentTransactions.CountAsync());
    }

    [TestMethod]
    public async Task Refund_UpdatesTransactionAndOrderStatus()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Course, courseId, null, 1) }, PaymentMethod.Manual, true, CancellationToken.None);
        var payment = await service.InitiatePaymentAsync(order.Order.Id, studentId, "Manual", "refund-key", CancellationToken.None);
        await service.ConfirmManualAsync(payment.Transaction.Id, Guid.NewGuid(), CancellationToken.None);

        await service.RefundAsync(payment.Transaction.Id, 40m, "partial", Guid.NewGuid(), CancellationToken.None);
        var tx = await db.PaymentTransactions.SingleAsync(t => t.Id == payment.Transaction.Id);
        Assert.AreEqual(PaymentStatus.PartiallyRefunded, tx.Status);
        Assert.AreEqual(40m, tx.RefundedAmount);

        await service.RefundAsync(payment.Transaction.Id, 60m, "rest", Guid.NewGuid(), CancellationToken.None);
        tx = await db.PaymentTransactions.SingleAsync(t => t.Id == payment.Transaction.Id);
        Assert.AreEqual(PaymentStatus.Refunded, tx.Status);
        Assert.AreEqual(OrderStatus.Refunded, (await db.PaymentOrders.SingleAsync(o => o.Id == order.Order.Id)).Status);
    }

    [TestMethod]
    public async Task InvalidWebhookSignature_IsRejected()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());
        var (order, _) = await SeedStripeTransaction(db, service, studentId, courseId);

        var payload = "{\"orderNumber\":\"" + order.OrderNumber + "\",\"status\":\"succeeded\"}";
        var ok = await service.HandleWebhookAsync("Stripe", payload, new Dictionary<string, string> { ["stripe-signature"] = "t=1,v1=deadbeef" }, CancellationToken.None);

        Assert.IsFalse(ok);
        Assert.AreEqual(0, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task MembershipPurchase_GrantsActiveMembership()
    {
        using var db = NewContext();
        var studentId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Ada", LastName = "Lovelace", Email = "ada@test.com", UserName = "ada" });
        db.MembershipPlans.Add(new MembershipPlan { Id = planId, Name = "Pro", Slug = "pro", MonthlyPrice = 50m, IsActive = true });
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());

        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Membership, null, planId, 1) }, PaymentMethod.Manual, true, CancellationToken.None);
        var payment = await service.InitiatePaymentAsync(order.Order.Id, studentId, "Manual", "mem-1", CancellationToken.None);
        await service.ConfirmManualAsync(payment.Transaction.Id, Guid.NewGuid(), CancellationToken.None);

        var membership = await db.UserMemberships.SingleAsync();
        Assert.AreEqual(planId, membership.MembershipPlanId);
        Assert.AreEqual(MembershipStatus.Active, membership.Status);
    }

    [TestMethod]
    public async Task MembershipUpgrade_SwitchesPlan()
    {
        using var db = NewContext();
        var studentId = Guid.NewGuid();
        var basicId = Guid.NewGuid();
        var proId = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Grace", LastName = "Hopper", Email = "grace@test.com", UserName = "grace" });
        db.MembershipPlans.Add(new MembershipPlan { Id = basicId, Name = "Basic", Slug = "basic", MonthlyPrice = 20m, IsActive = true });
        db.MembershipPlans.Add(new MembershipPlan { Id = proId, Name = "Pro", Slug = "pro", MonthlyPrice = 50m, IsActive = true });
        await db.SaveChangesAsync();
        var service = BuildService(db, Options());

        var basic = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Membership, null, basicId, 1) }, PaymentMethod.Manual, true, CancellationToken.None);
        var basicPay = await service.InitiatePaymentAsync(basic.Order.Id, studentId, "Manual", "up-1", CancellationToken.None);
        await service.ConfirmManualAsync(basicPay.Transaction.Id, Guid.NewGuid(), CancellationToken.None);

        var upgrade = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Membership, null, proId, 1) }, PaymentMethod.Manual, true, CancellationToken.None);
        var upgradePay = await service.InitiatePaymentAsync(upgrade.Order.Id, studentId, "Manual", "up-2", CancellationToken.None);
        await service.ConfirmManualAsync(upgradePay.Transaction.Id, Guid.NewGuid(), CancellationToken.None);

        var memberships = await db.UserMemberships.ToListAsync();
        Assert.AreEqual(1, memberships.Count);
        Assert.AreEqual(proId, memberships[0].MembershipPlanId);
        Assert.AreEqual(MembershipStatus.Active, memberships[0].Status);
    }

    private static PaymentOptions HesabPayOptions(string? pin = null) => new()
    {
        DefaultCurrency = "USD",
        TaxRatePercent = 0m,
        ManualBankName = "Test Bank",
        ManualBankAccount = "12345678",
        HesabPayApiKey = "test-key",
        HesabPayBaseUrl = "https://api-sandbox.hesab.com",
        HesabPayRedirectBaseUrl = "https://localhost:48840",
        HesabPayRefundPinEncrypted = pin ?? string.Empty
    };

    private static async Task<(PaymentOrder Order, PaymentTransaction Transaction)> SeedHesabPayTransaction(
        ApplicationDbContext db, PaymentProcessingService service, Guid studentId, Guid courseId)
    {
        var order = await service.CreateOrderAsync(studentId, new[] { new PricingItemRequest(OrderItemType.Course, courseId, null, 1) }, PaymentMethod.Wallet, true, CancellationToken.None);
        var transaction = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            OrderId = order.Order.Id,
            TransactionNumber = $"TXN-{Guid.NewGuid():N}",
            Provider = "HesabPay",
            ProviderReference = "sess_1",
            Amount = order.Order.TotalAmount,
            Currency = order.Order.Currency,
            Status = PaymentStatus.Pending,
            IdempotencyKey = Guid.NewGuid().ToString("N")
        };
        db.PaymentTransactions.Add(transaction);
        await db.SaveChangesAsync();
        return (order.Order, transaction);
    }

    private static HttpResponseMessage Json(string body) => new(System.Net.HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    [TestMethod]
    public async Task HesabPay_CreateSession_ReturnsHostedCheckoutUrl()
    {
        var responder = (HttpRequestMessage request) => request.RequestUri!.AbsolutePath.EndsWith("/payment/create-session")
            ? Json("{\"success\":true,\"session_id\":\"sess_1\",\"url\":\"https://pay.hesab.com/c/sess_1\"}")
            : new HttpResponseMessage(System.Net.HttpStatusCode.NotFound);

        var gateway = new HesabPayPaymentGateway(
            new StubHttpClientFactory(responder),
            Microsoft.Extensions.Options.Options.Create(HesabPayOptions()),
            Microsoft.Extensions.Options.Options.Create(new ApplicationFoundationOptions()));

        var result = await gateway.CreateIntentAsync(
            new PaymentIntentRequest(Guid.NewGuid(), "ORD-1", 100m, "USD", "key", null, "ada@test.com"),
            CancellationToken.None);

        Assert.AreEqual("HesabPay", result.Provider);
        Assert.AreEqual("sess_1", result.ProviderReference);
        Assert.AreEqual("https://pay.hesab.com/c/sess_1", result.CheckoutUrl);
        Assert.IsTrue(result.RequiresAction);
        Assert.AreEqual(PaymentStatus.Pending, result.Status);
    }

    [TestMethod]
    public async Task HesabPay_WebhookSuccess_VerifiesAndGrantsAccess()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, HesabPayOptions(), _ => Json("{\"success\":true}"));
        var (order, transaction) = await SeedHesabPayTransaction(db, service, studentId, courseId);

        var payload = "{\"signature\":\"sig\",\"timestamp\":\"1700000000\",\"transaction_id\":\"txn_1\",\"session_id\":\"sess_1\",\"user_id\":\""
            + order.OrderNumber + "\",\"success\":true,\"status\":\"success\"}";

        var ok = await service.HandleWebhookAsync("HesabPay", payload, new Dictionary<string, string>(), CancellationToken.None);

        Assert.IsTrue(ok);
        Assert.AreEqual(PaymentStatus.Succeeded, (await db.PaymentTransactions.SingleAsync(t => t.Id == transaction.Id)).Status);
        Assert.AreEqual(1, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task HesabPay_WebhookInvalidSignature_IsRejected()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, HesabPayOptions(), _ => Json("{\"success\":false}"));
        var (order, _) = await SeedHesabPayTransaction(db, service, studentId, courseId);

        var payload = "{\"signature\":\"sig\",\"timestamp\":\"1700000000\",\"transaction_id\":\"txn_1\",\"session_id\":\"sess_1\",\"user_id\":\""
            + order.OrderNumber + "\",\"success\":true}";

        var ok = await service.HandleWebhookAsync("HesabPay", payload, new Dictionary<string, string>(), CancellationToken.None);

        Assert.IsFalse(ok);
        Assert.AreEqual(0, await db.Enrollments.CountAsync());
        Assert.AreEqual(PaymentStatus.Pending, (await db.PaymentTransactions.SingleAsync()).Status);
    }

    [TestMethod]
    public async Task HesabPay_DuplicateWebhook_IsAppliedOnce()
    {
        using var db = NewContext();
        var (studentId, courseId) = SeedCourse(db, 100m);
        await db.SaveChangesAsync();
        var service = BuildService(db, HesabPayOptions(), _ => Json("{\"success\":true}"));
        var (order, _) = await SeedHesabPayTransaction(db, service, studentId, courseId);

        var payload = "{\"signature\":\"sig\",\"timestamp\":\"1700000000\",\"transaction_id\":\"txn_1\",\"session_id\":\"sess_1\",\"user_id\":\""
            + order.OrderNumber + "\",\"success\":true}";

        await service.HandleWebhookAsync("HesabPay", payload, new Dictionary<string, string>(), CancellationToken.None);
        await service.HandleWebhookAsync("HesabPay", payload, new Dictionary<string, string>(), CancellationToken.None);

        Assert.AreEqual(1, await db.PaymentWebhookEvents.CountAsync());
        Assert.AreEqual(1, await db.Enrollments.CountAsync());
    }

    [TestMethod]
    public async Task HesabPay_Refund_RequiresConfiguredPin()
    {
        var gateway = new HesabPayPaymentGateway(
            new StubHttpClientFactory(_ => Json("{\"success\":true}")),
            Microsoft.Extensions.Options.Options.Create(HesabPayOptions()),
            Microsoft.Extensions.Options.Options.Create(new ApplicationFoundationOptions()));

        var result = await gateway.RefundAsync(
            new RefundRequest(Guid.NewGuid(), "txn_1", 100m, "USD", "key"), CancellationToken.None);

        Assert.IsFalse(result.Succeeded);
        Assert.IsNotNull(result.Error);
    }

    private sealed class StubHttpClientFactory(Func<HttpRequestMessage, HttpResponseMessage> responder) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new StubHandler(responder));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }

    private sealed class NoopEmailSender : AlphaMedicalAcademy.Server.Auth.IEmailSender
    {
        public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}