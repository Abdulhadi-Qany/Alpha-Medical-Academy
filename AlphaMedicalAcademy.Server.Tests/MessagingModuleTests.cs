using System.Reflection;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using AlphaMedicalAcademy.Server.Services.Messaging;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class MessagingModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static MessagingService BuildService(ApplicationDbContext db, MessagingOptions? options = null)
    {
        var access = new MessagingAccessService(db);
        return new MessagingService(db, access, Options.Create(options ?? new MessagingOptions()), new FakeHubContext());
    }

    private static MessagingAdministrationService BuildAdmin(ApplicationDbContext db) => new(db);

    private static Guid SeedUser(ApplicationDbContext db, string name)
    {
        var id = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = id, UserName = $"{id}@test.local", Email = $"{id}@test.local", FirstName = name, LastName = "" });
        db.SaveChanges();
        return id;
    }

    private static void SeedSharedCourse(ApplicationDbContext db, Guid instructorId, Guid studentId)
    {
        var courseId = Guid.NewGuid();
        db.Courses.Add(new Course { Id = courseId, Title = "Shared Course", Status = CourseStatus.Published, InstructorUserId = instructorId });
        db.Enrollments.Add(new Enrollment { Id = Guid.NewGuid(), CourseId = courseId, StudentUserId = studentId, Status = EnrollmentStatus.Active, EnrolledAtUtc = DateTimeOffset.UtcNow });
        db.SaveChanges();
    }

    private static MessagingActor Actor(Guid id, string name, bool manage = false) => new(id, manage, name);

    [TestMethod]
    public async Task SendMessage_DeliversAndTracksUnreadAndRead()
    {
        await using var db = NewContext();
        var adminId = SeedUser(db, "Admin");
        var studentId = SeedUser(db, "Sam");
        var service = BuildService(db);

        var conversation = await service.CreateConversationAsync(Actor(adminId, "Admin", manage: true),
            new CreateConversationInput(studentId, "Help", ConversationKind.Support), CancellationToken.None);
        await service.SendMessageAsync(Actor(adminId, "Admin", manage: true), conversation.Id,
            new SendMessageInput("Hello there", null), CancellationToken.None);

        var unread = await service.UnreadCountAsync(Actor(studentId, "Sam"), CancellationToken.None);
        Assert.AreEqual(1, unread.Count);

        var detail = await service.GetConversationAsync(Actor(studentId, "Sam"), conversation.Id, 50, null, CancellationToken.None);
        Assert.AreEqual(1, detail.Messages.Count);
        Assert.AreEqual("Hello there", detail.Messages[0].Body);

        var afterRead = await service.UnreadCountAsync(Actor(studentId, "Sam"), CancellationToken.None);
        Assert.AreEqual(0, afterRead.Count);
    }

    [TestMethod]
    public async Task EditWithinWindow_AndRetract()
    {
        await using var db = NewContext();
        var adminId = SeedUser(db, "Admin");
        var studentId = SeedUser(db, "Sam");
        var service = BuildService(db);
        var conversation = await service.CreateConversationAsync(Actor(adminId, "Admin", manage: true),
            new CreateConversationInput(studentId, null, ConversationKind.Support), CancellationToken.None);
        var sent = await service.SendMessageAsync(Actor(studentId, "Sam"), conversation.Id, new SendMessageInput("original", null), CancellationToken.None);

        var edited = await service.EditMessageAsync(Actor(studentId, "Sam"), conversation.Id, sent.Id, new EditMessageInput("updated"), CancellationToken.None);
        Assert.AreEqual(MessageStatus.Edited, edited.Status);
        Assert.AreEqual("updated", edited.Body);

        await service.RetractMessageAsync(Actor(studentId, "Sam"), conversation.Id, sent.Id, CancellationToken.None);
        var detail = await service.GetConversationAsync(Actor(adminId, "Admin", manage: true), conversation.Id, 50, null, CancellationToken.None, markRead: false);
        Assert.AreEqual(MessageStatus.Retracted, detail.Messages[0].Status);
    }

    [TestMethod]
    public async Task AttachmentValidationRejectsBadData()
    {
        await using var db = NewContext();
        var adminId = SeedUser(db, "Admin");
        var studentId = SeedUser(db, "Sam");
        var service = BuildService(db);
        var conversation = await service.CreateConversationAsync(Actor(adminId, "Admin", manage: true),
            new CreateConversationInput(studentId, null, ConversationKind.Support), CancellationToken.None);

        await AssertThrowsAsync<MessagingException>(() => service.SendMessageAsync(Actor(studentId, "Sam"), conversation.Id,
            new SendMessageInput("see file", new[] { new MessageAttachmentInput("x.txt", "text/plain", "not-a-data-url") }), CancellationToken.None));
    }

    [TestMethod]
    public async Task RateLimit_BlocksRapidMessages()
    {
        await using var db = NewContext();
        var adminId = SeedUser(db, "Admin");
        var studentId = SeedUser(db, "Sam");
        var service = BuildService(db, new MessagingOptions { MaxMessagesPerMinute = 1 });
        var conversation = await service.CreateConversationAsync(Actor(adminId, "Admin", manage: true),
            new CreateConversationInput(studentId, null, ConversationKind.Support), CancellationToken.None);

        await service.SendMessageAsync(Actor(studentId, "Sam"), conversation.Id, new SendMessageInput("first message", null), CancellationToken.None);
        await AssertThrowsAsync<MessagingException>(() => service.SendMessageAsync(Actor(studentId, "Sam"), conversation.Id,
            new SendMessageInput("second message", null), CancellationToken.None));
    }

    [TestMethod]
    public async Task DirectMessaging_RequiresSharedCourse()
    {
        await using var db = NewContext();
        var instructorId = SeedUser(db, "Dr. Who");
        var studentId = SeedUser(db, "Sam");
        var outsiderId = SeedUser(db, "Outsider");
        var service = BuildService(db);

        await AssertThrowsAsync<MessagingException>(() => service.CreateConversationAsync(Actor(studentId, "Sam"),
            new CreateConversationInput(instructorId, null, ConversationKind.Direct), CancellationToken.None));

        SeedSharedCourse(db, instructorId, studentId);
        var conversation = await service.CreateConversationAsync(Actor(studentId, "Sam"),
            new CreateConversationInput(instructorId, null, ConversationKind.Direct), CancellationToken.None);
        Assert.AreEqual(conversation.Id, conversation.Id);
        Assert.IsTrue(conversation.Participants.Any(p => p.UserId == instructorId));
    }

    [TestMethod]
    public async Task BlockPreventsMessaging()
    {
        await using var db = NewContext();
        var adminId = SeedUser(db, "Admin");
        var studentId = SeedUser(db, "Sam");
        var service = BuildService(db);
        var conversation = await service.CreateConversationAsync(Actor(adminId, "Admin", manage: true),
            new CreateConversationInput(studentId, null, ConversationKind.Support), CancellationToken.None);

        await service.BlockAsync(Actor(studentId, "Sam"), adminId, CancellationToken.None);
        await AssertThrowsAsync<MessagingException>(() => service.SendMessageAsync(Actor(studentId, "Sam"), conversation.Id,
            new SendMessageInput("blocked?", null), CancellationToken.None));
    }

    [TestMethod]
    public async Task Report_IsListedForAdministrators()
    {
        await using var db = NewContext();
        var adminId = SeedUser(db, "Admin");
        var studentId = SeedUser(db, "Sam");
        var service = BuildService(db);
        var admin = BuildAdmin(db);
        var conversation = await service.CreateConversationAsync(Actor(adminId, "Admin", manage: true),
            new CreateConversationInput(studentId, null, ConversationKind.Support), CancellationToken.None);

        await service.ReportAsync(Actor(studentId, "Sam"), conversation.Id, null, MessageReportReason.Harassment, "rude", CancellationToken.None);
        var reports = await admin.ListReportsAsync(MessageReportStatus.Open, 1, 20, CancellationToken.None);
        Assert.AreEqual(1, reports.TotalCount);
    }

    private static async Task AssertThrowsAsync<TException>(Func<Task> action) where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }
        Assert.Fail($"Expected {typeof(TException).Name} was not thrown.");
    }

    private sealed class FakeHubContext : IHubContext<MessagingHub>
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