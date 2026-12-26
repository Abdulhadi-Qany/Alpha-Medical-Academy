using System.Reflection;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class NotificationModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Guid SeedUser(ApplicationDbContext db, string name, string email)
    {
        var id = Guid.NewGuid();
        db.Users.Add(new ApplicationUser
        {
            Id = id, UserName = $"{id}@test.local", Email = email, FirstName = name, LastName = "Lee",
            PhoneNumber = "+15550001111"
        });
        db.SaveChanges();
        return id;
    }

    private static NotificationService BuildService(ApplicationDbContext db, NotificationOptions? options = null,
        IEmailSender? emailSender = null)
    {
        var opts = options ?? new NotificationOptions { MaxAttempts = 3, InitialRetryDelaySeconds = 1 };
        var preferenceService = new NotificationPreferenceService(db, Options.Create(opts));
        var templateService = new EmailTemplateService(db);
        var sender = emailSender ?? new RecordingEmailSender();
        var providers = new Dictionary<NotificationChannel, INotificationChannelProvider>
        {
            [NotificationChannel.Email] = new TestEmailProvider(sender, templateService),
            [NotificationChannel.Sms] = new TestSmsProvider(),
            [NotificationChannel.WebPush] = new TestWebPushProvider()
        };
        return new NotificationService(db, preferenceService, providers, new FakeHubContext(),
            Options.Create(opts), new NullLogger<NotificationService>());
    }

    [TestMethod]
    public async Task Notify_CreatesInAppNotificationAndEnqueuesEmail()
    {
        await using var db = NewContext();
        var userId = SeedUser(db, "Sam", "sam@test.com");
        var service = BuildService(db);

        var id = await service.NotifyAsync(userId, NotificationCategory.Enrollment, "Enrolled",
            "You are enrolled in Anatomy", link: "/courses/1", emailTemplateKey: "enrollment");

        Assert.IsNotNull(id);
        var notification = await db.InAppNotifications.SingleAsync(n => n.Id == id);
        Assert.AreEqual("Enrollment", notification.Category);
        var jobs = await db.NotificationDeliveryJobs.Where(j => j.NotificationId == id).ToListAsync();
        Assert.AreEqual(1, jobs.Count);
        Assert.AreEqual(NotificationChannel.Email, jobs[0].Channel);
        Assert.AreEqual(NotificationDeliveryStatus.Pending, jobs[0].Status);
    }

    [TestMethod]
    public async Task Notify_IsIdempotentByDedupeKey()
    {
        await using var db = NewContext();
        var userId = SeedUser(db, "Sam", "sam@test.com");
        var service = BuildService(db);

        var first = await service.NotifyAsync(userId, NotificationCategory.Payment, "Paid", "Receipt", dedupeKey: "pay:1");
        var second = await service.NotifyAsync(userId, NotificationCategory.Payment, "Paid", "Receipt", dedupeKey: "pay:1");

        Assert.AreEqual(first, second);
        Assert.AreEqual(1, await db.InAppNotifications.CountAsync(n => n.RecipientUserId == userId));
    }

    [TestMethod]
    public async Task Dispatch_MarksEmailSent()
    {
        await using var db = NewContext();
        var userId = SeedUser(db, "Sam", "sam@test.com");
        var sender = new RecordingEmailSender();
        var service = BuildService(db, emailSender: sender);

        var id = await service.NotifyAsync(userId, NotificationCategory.Certificate, "Certificate ready", "Yay");
        var delivered = await service.DispatchPendingAsync(CancellationToken.None);

        Assert.AreEqual(1, delivered);
        Assert.AreEqual(1, sender.Sent.Count);
        var job = await db.NotificationDeliveryJobs.SingleAsync(j => j.NotificationId == id);
        Assert.AreEqual(NotificationDeliveryStatus.Sent, job.Status);
        Assert.AreEqual(1, job.Attempts);
    }

    [TestMethod]
    public async Task Dispatch_FailsAfterMaxAttempts()
    {
        await using var db = NewContext();
        var userId = SeedUser(db, "Sam", "sam@test.com");
        var sender = new ThrowingEmailSender();
        var service = BuildService(db, new NotificationOptions { MaxAttempts = 1, InitialRetryDelaySeconds = 1 }, sender);

        var id = await service.NotifyAsync(userId, NotificationCategory.Account, "Hi", "Message");
        await service.DispatchPendingAsync(CancellationToken.None);

        var job = await db.NotificationDeliveryJobs.SingleAsync(j => j.NotificationId == id);
        Assert.AreEqual(NotificationDeliveryStatus.Failed, job.Status);
        Assert.AreEqual(1, job.Attempts);
    }

    [TestMethod]
    public async Task DisabledEmailPreference_ProducesNoEmailJob()
    {
        await using var db = NewContext();
        var userId = SeedUser(db, "Sam", "sam@test.com");
        var preferenceService = new NotificationPreferenceService(db, Options.Create(new NotificationOptions()));
        await preferenceService.SaveAsync(userId, new[]
        {
            new NotificationPreferenceDto(NotificationCategory.Account, InApp: true, Email: false, Sms: false, WebPush: false)
        }, CancellationToken.None);
        var service = BuildService(db);

        var id = await service.NotifyAsync(userId, NotificationCategory.Account, "Hi", "Message");

        Assert.AreEqual(0, await db.NotificationDeliveryJobs.CountAsync(j => j.NotificationId == id));
        Assert.AreEqual(1, await db.InAppNotifications.CountAsync(n => n.Id == id));
    }

    [TestMethod]
    public async Task Template_RendersTokens()
    {
        await using var db = NewContext();
        var templateService = new EmailTemplateService(db);
        await templateService.EnsureSeededAsync(CancellationToken.None);
        var dispatch = new NotificationDispatch(Guid.NewGuid(), "sam@test.com", null, "Sam", "Lee",
            NotificationCategory.Enrollment, "Enrolled", "You are in", "/courses/1", "enrollment");

        var rendered = await templateService.RenderAsync("enrollment", dispatch, CancellationToken.None);

        Assert.IsTrue(rendered.Subject.Contains("Enrolled", StringComparison.Ordinal));
        Assert.IsTrue(rendered.BodyHtml.Contains("Sam", StringComparison.Ordinal));
        Assert.IsTrue(rendered.BodyHtml.Contains("/courses/1", StringComparison.Ordinal));
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = new();
        public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            Sent.Add((recipient, subject, htmlBody));
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingEmailSender : IEmailSender
    {
        public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
            => throw new InvalidOperationException("SMTP unavailable");
    }

    private sealed class TestEmailProvider(IEmailSender sender, EmailTemplateService templates) : INotificationChannelProvider
    {
        public NotificationChannel Channel => NotificationChannel.Email;
        public async Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken)
        {
            var rendered = await templates.RenderAsync(dispatch.TemplateKey, dispatch, cancellationToken);
            await sender.SendAsync(dispatch.RecipientEmail!, rendered.Subject, rendered.BodyHtml, cancellationToken);
            return "email";
        }
    }

    private sealed class TestSmsProvider : INotificationChannelProvider
    {
        public NotificationChannel Channel => NotificationChannel.Sms;
        public Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken) => Task.FromResult<string?>("sms");
    }

    private sealed class TestWebPushProvider : INotificationChannelProvider
    {
        public NotificationChannel Channel => NotificationChannel.WebPush;
        public Task<string?> SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken) => Task.FromResult<string?>("push");
    }

    private sealed class NullLogger<T> : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => false;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) { }
    }

    private sealed class FakeHubContext : IHubContext<NotificationHub>
    {
        public IHubClients Clients { get; } = new FakeHubClients();
        public IGroupManager Groups { get; } = new FakeGroupManager();
    }

    private sealed class FakeHubClients : IHubClients
    {
        public IClientProxy All => new FakeProxy();
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => new FakeProxy();
        public IClientProxy Client(string connectionId) => new FakeProxy();
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => new FakeProxy();
        public IClientProxy Group(string groupName) => new FakeProxy();
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => new FakeProxy();
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => new FakeProxy();
        public IClientProxy User(string userId) => new FakeProxy();
        public IClientProxy Users(IReadOnlyList<string> userIds) => new FakeProxy();
    }

    private sealed class FakeGroupManager : IGroupManager
    {
        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeProxy : IClientProxy
    {
        public Task SendAsync(MethodInfo method, object?[] arguments, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendCoreAsync(string method, object?[] arguments, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}