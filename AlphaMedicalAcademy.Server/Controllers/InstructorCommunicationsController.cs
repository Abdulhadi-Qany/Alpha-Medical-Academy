using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using AlphaMedicalAcademy.Server.Services.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/communications")]
[Authorize]
public sealed class InstructorCommunicationsController(
    ApplicationDbContext dbContext,
    InstructorProfileService profiles,
    MessagingService messaging,
    AnnouncementService announcements) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        var conversations = await dbContext.MessageParticipants.AsNoTracking()
            .CountAsync(p => p.UserId == profile.UserId, cancellationToken);
        var unread = await dbContext.Messages.AsNoTracking()
            .CountAsync(m => m.Conversation.Participants.Any(p => p.UserId == profile.UserId)
                && m.SenderUserId != profile.UserId
                && m.CreatedAtUtc > dbContext.MessageParticipants
                    .Where(p => p.ConversationId == m.ConversationId && p.UserId == profile.UserId)
                    .Select(p => p.LastReadAtUtc ?? DateTimeOffset.MinValue).FirstOrDefault(),
                cancellationToken);
        var unanswered = await dbContext.ForumDiscussions.AsNoTracking()
            .CountAsync(d => d.CourseId != null && courseIds.Contains(d.CourseId.Value)
                && d.Status == ContentStatus.Visible && !d.IsAnswered, cancellationToken);
        var activeDiscussions = await dbContext.ForumDiscussions.AsNoTracking()
            .CountAsync(d => d.CourseId != null && courseIds.Contains(d.CourseId.Value)
                && d.Status == ContentStatus.Visible
                && d.LastActivityAtUtc >= DateTimeOffset.UtcNow.AddDays(-30), cancellationToken);
        var announcementQuery = dbContext.Announcements.AsNoTracking()
            .Where(a => courseIds.Contains(a.CourseId) && !a.IsArchived);
        var totalAnnouncements = await announcementQuery.CountAsync(cancellationToken);
        var publishedAnnouncements = await announcementQuery.CountAsync(a => a.Status == AnnouncementStatus.Published
            && (a.ExpiresAtUtc == null || a.ExpiresAtUtc >= DateTimeOffset.UtcNow), cancellationToken);
        var pendingReports = await dbContext.ForumReports.AsNoTracking()
            .CountAsync(r => r.Discussion != null && r.Discussion.CourseId != null
                && courseIds.Contains(r.Discussion.CourseId.Value)
                && r.Status == ReportStatus.Open, cancellationToken);

        var recentConversations = await dbContext.MessageParticipants.AsNoTracking()
            .Where(p => p.UserId == profile.UserId)
            .OrderByDescending(p => p.Conversation.LastMessageAtUtc)
            .Take(8)
            .Select(p => new CommunicationConversationSummary(
                p.ConversationId,
                p.Conversation.Subject,
                p.Conversation.CourseId,
                p.Conversation.Messages.OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => m.Body).FirstOrDefault(),
                p.Conversation.LastMessageAtUtc,
                p.IsPinned,
                p.IsArchived))
            .ToListAsync(cancellationToken);

        var recentDiscussions = await dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.CourseId != null && courseIds.Contains(d.CourseId.Value)
                && d.Status == ContentStatus.Visible)
            .OrderByDescending(d => d.LastActivityAtUtc).Take(8)
            .Select(d => new CommunicationDiscussionSummary(
                d.Id, d.Title, d.CourseId, d.Category.ToString(),
                d.Replies.Count(r => r.Status == ContentStatus.Visible),
                d.IsAnswered, d.IsPinned, d.LastActivityAtUtc))
            .ToListAsync(cancellationToken);

        var recentAnnouncements = await announcementQuery
            .OrderByDescending(a => a.PublishedAtUtc).Take(8)
            .Select(a => new CommunicationAnnouncementSummary(
                a.Id, a.Title, a.CourseId, a.Status.ToString(),
                a.Priority.ToString(), a.PublishedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new InstructorCommunicationDashboard(
            conversations, unread, unanswered, activeDiscussions,
            totalAnnouncements, publishedAnnouncements, pendingReports,
            recentConversations, recentDiscussions, recentAnnouncements));
    }

    [HttpGet("eligible-students")]
    public async Task<IActionResult> EligibleStudents([FromQuery] Guid courseId,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var canManage = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == profile.Id && a.CourseId == courseId, cancellationToken);
        if (!canManage) return Forbid();
        var now = DateTimeOffset.UtcNow;
        var students = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                && (e.ExpiresAtUtc == null || e.ExpiresAtUtc > now))
            .Select(e => new CommunicationStudentSummary(
                e.StudentUserId,
                e.Student.FirstName + " " + e.Student.LastName,
                e.Student.Email,
                e.CourseId,
                e.Course.Title,
                e.EnrolledAtUtc))
            .Distinct()
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
        return Ok(students);
    }

    [HttpPost("conversations")]
    public async Task<IActionResult> CreateConversation([FromBody] CreateCommunicationConversationRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var detail = await messaging.CreateConversationAsync(
                new MessagingActor(userId, true, "Instructor"),
                new CreateConversationInput(request.StudentUserId, request.Subject,
                    ConversationKind.Direct, request.CourseId),
                cancellationToken);
            return Ok(detail);
        }
        catch (MessagingException exception)
        {
            return new ObjectResult(new ProblemDetails { Status = exception.Status, Title = exception.Title })
            { StatusCode = exception.Status };
        }
    }

    [HttpPut("conversations/{conversationId:guid}/preference")]
    public async Task<IActionResult> UpdateConversationPreference(Guid conversationId,
        [FromBody] ConversationPreferenceRequest request, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var participant = await dbContext.MessageParticipants
            .SingleOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);
        if (participant is null) return NotFound();
        participant.IsPinned = request.Pinned;
        participant.IsMuted = request.Muted;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("announcements")]
    public async Task<IActionResult> Announcements([FromQuery] Guid? courseId,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var items = await dbContext.Announcements.AsNoTracking()
            .Where(a => courseIds.Contains(a.CourseId) && !a.IsArchived)
            .OrderByDescending(a => a.PublishedAtUtc)
            .Select(a => new CommunicationAnnouncementDetail(
                a.Id, a.CourseId, a.Course != null ? a.Course.Title : null,
                a.Title, a.Content, a.Type.ToString(), a.Status.ToString(),
                a.Priority.ToString(), a.TargetAudience, a.PublishedAtUtc,
                a.ExpiresAtUtc, a.CreatedAtUtc, a.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("announcements")]
    public async Task<IActionResult> CreateAnnouncement([FromBody] CreateCommunicationAnnouncementRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == profile.Id && a.CourseId == request.CourseId
                && a.CanManageContent, cancellationToken))
            return Forbid();
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Title and content are required." });
        if (!Enum.TryParse<AnnouncementType>(request.Type, true, out var type))
            type = AnnouncementType.General;

        var announcement = await announcements.CreateAsync(profile.Id, new InstructorAnnouncementInput(
            request.CourseId, null, request.Title, request.Content, type,
            request.IsPinned, request.SendEmail, request.PublishAtUtc, request.ExpiresAtUtc),
            cancellationToken);

        announcement.Status = request.PublishAtUtc is DateTimeOffset publishAt && publishAt > DateTimeOffset.UtcNow
            ? AnnouncementStatus.Scheduled
            : AnnouncementStatus.Published;
        announcement.Priority = Enum.TryParse<AnnouncementPriority>(request.Priority, true, out var priority)
            ? priority
            : AnnouncementPriority.Normal;
        announcement.TargetAudience = string.IsNullOrWhiteSpace(request.TargetAudience)
            ? "EnrolledStudents"
            : request.TargetAudience.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(announcement);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var settings = await dbContext.InstructorCommunicationSettings.AsNoTracking()
            .SingleOrDefaultAsync(s => s.InstructorProfileId == profile.Id, cancellationToken);
        return Ok(settings ?? new InstructorCommunicationSettings
        {
            Id = Guid.Empty,
            InstructorProfileId = profile.Id
        });
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] CommunicationSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var settings = await dbContext.InstructorCommunicationSettings
            .SingleOrDefaultAsync(s => s.InstructorProfileId == profile.Id, cancellationToken);
        if (settings is null)
        {
            settings = new InstructorCommunicationSettings
            {
                Id = Guid.NewGuid(),
                InstructorProfileId = profile.Id
            };
            dbContext.InstructorCommunicationSettings.Add(settings);
        }
        settings.StudentMessagesEnabled = request.StudentMessagesEnabled;
        settings.ReadReceiptsEnabled = request.ReadReceiptsEnabled;
        settings.InAppNotificationsEnabled = request.InAppNotificationsEnabled;
        settings.EmailNotificationsEnabled = request.EmailNotificationsEnabled;
        settings.NotificationFrequency = request.NotificationFrequency?.Trim() ?? "Immediate";
        settings.DefaultAnnouncementTimezone = request.DefaultAnnouncementTimezone?.Trim() ?? "UTC";
        settings.DefaultAnnouncementPriority = Enum.TryParse<AnnouncementPriority>(request.DefaultAnnouncementPriority, true, out var priority)
            ? priority
            : AnnouncementPriority.Normal;
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? query,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(query)) return Ok(new { conversations = Array.Empty<object>(), discussions = Array.Empty<object>(), announcements = Array.Empty<object>() });
        var term = query.Trim();
        var courseIds = await GetCourseIdsAsync(profile.Id, cancellationToken);
        var conversations = await dbContext.Messages.AsNoTracking()
            .Where(m => m.Conversation.Participants.Any(p => p.UserId == profile.UserId)
                && m.Body.Contains(term))
            .OrderByDescending(m => m.CreatedAtUtc).Take(25)
            .Select(m => new { m.Id, m.ConversationId, m.Body, m.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var discussions = await dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.CourseId != null && courseIds.Contains(d.CourseId.Value)
                && (d.Title.Contains(term) || d.Body.Contains(term)))
            .OrderByDescending(d => d.LastActivityAtUtc).Take(25)
            .Select(d => new { d.Id, d.Title, d.CourseId, d.LastActivityAtUtc })
            .ToListAsync(cancellationToken);
        var announcements = await dbContext.Announcements.AsNoTracking()
            .Where(a => courseIds.Contains(a.CourseId) && !a.IsArchived
                && (a.Title.Contains(term) || a.Content.Contains(term)))
            .OrderByDescending(a => a.PublishedAtUtc).Take(25)
            .Select(a => new { a.Id, a.Title, a.CourseId, a.PublishedAtUtc })
            .ToListAsync(cancellationToken);
        return Ok(new { conversations, discussions, announcements });
    }

    private async Task<List<Guid>> GetCourseIdsAsync(Guid profileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profileId)
            .Select(a => a.CourseId).Distinct().ToListAsync(cancellationToken);
    }

    private async Task<InstructorProfile?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId)
            ? await profiles.GetByUserIdAsync(userId, cancellationToken)
            : null;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record CommunicationConversationSummary(Guid Id, string? Subject, Guid? CourseId,
        string? LastMessagePreview, DateTimeOffset? LastMessageAtUtc, bool IsPinned, bool IsArchived);
    public sealed record CommunicationDiscussionSummary(Guid Id, string Title, Guid? CourseId,
        string Category, int ReplyCount, bool IsAnswered, bool IsPinned, DateTimeOffset LastActivityAtUtc);
    public sealed record CommunicationAnnouncementSummary(Guid Id, string Title, Guid CourseId,
        string Status, string Priority, DateTimeOffset PublishedAtUtc);
    public sealed record CommunicationAnnouncementDetail(Guid Id, Guid CourseId, string? CourseTitle,
        string Title, string Content, string Type, string Status, string Priority, string TargetAudience,
        DateTimeOffset PublishedAtUtc, DateTimeOffset? ExpiresAtUtc, DateTimeOffset CreatedAtUtc,
        DateTimeOffset UpdatedAtUtc);
    public sealed record CommunicationStudentSummary(Guid StudentUserId, string Name, string Email,
        Guid CourseId, string CourseTitle, DateTimeOffset EnrolledAtUtc);
    public sealed record InstructorCommunicationDashboard(int TotalConversations, int UnreadMessages,
        int UnansweredQuestions, int ActiveCourseDiscussions, int TotalAnnouncements,
        int PublishedAnnouncements, int PendingModerationItems,
        IReadOnlyList<CommunicationConversationSummary> RecentConversations,
        IReadOnlyList<CommunicationDiscussionSummary> RecentDiscussions,
        IReadOnlyList<CommunicationAnnouncementSummary> RecentAnnouncements);
    public sealed record CreateCommunicationConversationRequest(Guid StudentUserId, Guid? CourseId, string? Subject);
    public sealed record ConversationPreferenceRequest(bool Pinned, bool Muted);
    public sealed record CreateCommunicationAnnouncementRequest(Guid CourseId, string Title,
        string Content, string? Type, string? Priority, string? TargetAudience,
        bool IsPinned, bool SendEmail, DateTimeOffset? PublishAtUtc, DateTimeOffset? ExpiresAtUtc);
    public sealed record CommunicationSettingsRequest(bool StudentMessagesEnabled, bool ReadReceiptsEnabled,
        bool InAppNotificationsEnabled, bool EmailNotificationsEnabled, string? NotificationFrequency,
        string? DefaultAnnouncementTimezone, string? DefaultAnnouncementPriority);
}
