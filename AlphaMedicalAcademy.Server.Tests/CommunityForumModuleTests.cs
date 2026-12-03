using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Community;
using AlphaMedicalAcademy.Server.Services.Learning;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class CommunityForumModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static (ForumService Forum, ForumModerationService Moderation, ApplicationDbContext Db) BuildServices(ApplicationDbContext db)
    {
        var learningEligibilityMock = new Mock<ILearningEligibilityService>();
        learningEligibilityMock.Setup(x => x.CheckEligibilityAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LearningEligibilityResult(true, [], EnrollmentStatus.Active, null, null, null, true, true, true));
        
        var access = new ForumAccessService(db, learningEligibilityMock.Object);
        var spam = new ForumSpamGuard(db);
        var notifications = new ForumNotificationService(db);
        var forum = new ForumService(db, access, spam, notifications);
        var moderation = new ForumModerationService(db, access, notifications);
        return (forum, moderation, db);
    }

    private static ForumActor Actor(ApplicationDbContext db, Guid id, string name = "Member", bool moderator = false)
    {
        if (!db.Users.Any(u => u.Id == id))
        {
            db.Users.Add(new ApplicationUser { Id = id, UserName = $"{id}@test.local", Email = $"{id}@test.local", FirstName = name, LastName = "" });
            db.SaveChanges();
        }
        return new ForumActor(id, moderator, name);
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

    [TestMethod]
    public async Task CreateAndGetDiscussion_Works()
    {
        await using var db = NewContext();
        var (forum, _, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");

        var created = await forum.CreateAsync(author, new CreateDiscussionInput(
            "How to interpret ECG", "What is the best way to read an ECG axis?", DiscussionCategory.General,
            null, null, "ecg,cardiology", null), CancellationToken.None);

        Assert.IsTrue(created.Id != Guid.Empty);
        Assert.AreEqual("How to interpret ECG", created.Title);
        Assert.AreEqual(author.UserId, created.AuthorUserId);

        var fetched = await forum.GetAsync(author, created.Id, CancellationToken.None);
        Assert.AreEqual(created.Id, fetched.Id);
        Assert.AreEqual(1, fetched.ViewCount);
    }

    [TestMethod]
    public async Task NestedRepliesRespectDepthLimit()
    {
        await using var db = NewContext();
        var (forum, _, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");
        var replier = Actor(db, Guid.NewGuid(), "Bob");
        var created = await forum.CreateAsync(author, new CreateDiscussionInput(
            "Depth test", "Testing nested reply depth limits here.", DiscussionCategory.General, null, null, null, null), CancellationToken.None);

        Guid? parent = null;
        for (var depth = 1; depth <= 4; depth++)
        {
            var reply = await forum.AddReplyAsync(replier, created.Id, new AddReplyInput($"reply level {depth}", parent, null), CancellationToken.None);
            parent = reply.Id;
        }

        await AssertThrowsAsync<ForumException>(() =>
            forum.AddReplyAsync(replier, created.Id, new AddReplyInput("too deep", parent, null), CancellationToken.None));
    }

    [TestMethod]
    public async Task VoteTogglesAndAccumulates()
    {
        await using var db = NewContext();
        var (forum, _, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");
        var voter = Actor(db, Guid.NewGuid(), "Bob");
        var created = await forum.CreateAsync(author, new CreateDiscussionInput(
            "Vote test", "Voting on this discussion should work.", DiscussionCategory.General, null, null, null, null), CancellationToken.None);

        var up = await forum.VoteDiscussionAsync(voter, created.Id, 1, CancellationToken.None);
        Assert.AreEqual(1, up.Score);
        Assert.AreEqual(1, up.ViewerVote);

        var removed = await forum.VoteDiscussionAsync(voter, created.Id, 1, CancellationToken.None);
        Assert.AreEqual(0, removed.Score);
        Assert.IsNull(removed.ViewerVote);

        var down = await forum.VoteDiscussionAsync(voter, created.Id, -1, CancellationToken.None);
        Assert.AreEqual(-1, down.Score);
    }

    [TestMethod]
    public async Task AuthorCanMarkAnswer()
    {
        await using var db = NewContext();
        var (forum, _, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");
        var helper = Actor(db, Guid.NewGuid(), "Bob");
        var created = await forum.CreateAsync(author, new CreateDiscussionInput(
            "Question", "Please answer this question for me.", DiscussionCategory.General, null, null, null, null), CancellationToken.None);
        var reply = await forum.AddReplyAsync(helper, created.Id, new AddReplyInput("Here is the answer", null, null), CancellationToken.None);

        var answered = await forum.MarkAnswerAsync(author, created.Id, reply.Id, CancellationToken.None);
        Assert.IsTrue(answered.IsAnswered);
        Assert.AreEqual(reply.Id, answered.AnsweredReplyId);
        Assert.IsTrue(answered.Replies.Single().IsAnswer);
    }

    [TestMethod]
    public async Task ClinicalCaseRejectsIdentifiablePatientInfo()
    {
        await using var db = NewContext();
        var (forum, _, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");

        await AssertThrowsAsync<ForumException>(() =>
            forum.CreateAsync(author, new CreateDiscussionInput(
                "Case review", "Patient email is john.doe@example.com and record 123456789.", DiscussionCategory.ClinicalCase,
                null, null, "case", null), CancellationToken.None));
    }

    [TestMethod]
    public async Task DuplicateDiscussionIsRejectedBySpamGuard()
    {
        await using var db = NewContext();
        var (forum, _, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");
        var input = new CreateDiscussionInput("Spam title", "This is a duplicate body that should be blocked.", DiscussionCategory.General, null, null, null, null);

        await forum.CreateAsync(author, input, CancellationToken.None);
        await AssertThrowsAsync<ForumException>(() => forum.CreateAsync(author, input, CancellationToken.None));
    }

    [TestMethod]
    public async Task ReportAndModerationHideContent()
    {
        await using var db = NewContext();
        var (forum, moderation, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");
        var reporter = Actor(db, Guid.NewGuid(), "Bob");
        var moderator = Actor(db, Guid.NewGuid(), "Mod", moderator: true);
        var created = await forum.CreateAsync(author, new CreateDiscussionInput(
            "Reportable", "This content will be reported and hidden.", DiscussionCategory.General, null, null, null, null), CancellationToken.None);

        await forum.ReportAsync(reporter, created.Id, new ReportInput(ReportReason.Spam, "spam"), CancellationToken.None);
        var reports = await moderation.ListReportsAsync(ReportStatus.Open, 1, 20, CancellationToken.None);
        Assert.AreEqual(1, reports.TotalCount);

        await moderation.ReviewReportAsync(moderator, reports.Items[0].Id, ReportReviewDecision.HideContent, "hidden", CancellationToken.None);
        var after = await db.ForumDiscussions.AsNoTracking().SingleAsync(d => d.Id == created.Id, CancellationToken.None);
        Assert.AreEqual(ContentStatus.Hidden, after.Status);
    }

    [TestMethod]
    public async Task SuspensionBlocksPosting()
    {
        await using var db = NewContext();
        var (forum, moderation, _) = BuildServices(db);
        var author = Actor(db, Guid.NewGuid(), "Alice");
        var moderator = Actor(db, Guid.NewGuid(), "Mod", moderator: true);

        await moderation.SuspendPostingAsync(moderator, author.UserId, "Repeated abuse", null, CancellationToken.None);

        await AssertThrowsAsync<ForumException>(() =>
            forum.CreateAsync(author, new CreateDiscussionInput("Blocked", "This should be blocked while suspended.", DiscussionCategory.General, null, null, null, null), CancellationToken.None));
    }
}