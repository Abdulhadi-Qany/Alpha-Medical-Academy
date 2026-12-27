using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Messaging;

public sealed class MessagingAdministrationService(ApplicationDbContext dbContext)
{
    public async Task<AdminConversationPage> ListConversationsAsync(string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.MessageConversations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                (c.Subject != null && c.Subject.Contains(term))
                || c.Participants.Any(p => (p.User.FirstName + " " + p.User.LastName).Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(c => c.LastMessageAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new AdminConversationItem(
                c.Id, c.Kind, c.Subject, c.CreatedAtUtc, c.LastMessageAtUtc,
                c.Participants.Select(p => p.User.FirstName + " " + p.User.LastName).ToList(),
                c.Messages.Count()))
            .ToListAsync(cancellationToken);
        return new AdminConversationPage(items, page, pageSize, totalCount);
    }

    public async Task<MessagingSummary> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var totalMessages = await dbContext.Messages.CountAsync(cancellationToken);
        var activeConversations = await dbContext.MessageConversations.CountAsync(cancellationToken);
        var today = DateTimeOffset.UtcNow.Date;
        var messagesToday = await dbContext.Messages.CountAsync(m => m.CreatedAtUtc >= today, cancellationToken);
        var unread = await dbContext.MessageParticipants.CountAsync(p => p.LastReadAtUtc == null || p.LastReadAtUtc < p.Conversation.LastMessageAtUtc, cancellationToken);
        var reported = await dbContext.MessageReports.CountAsync(r => r.Status == MessageReportStatus.Open || r.Status == MessageReportStatus.UnderReview, cancellationToken);
        return new MessagingSummary(totalMessages, activeConversations, messagesToday, unread, 0, reported);
    }

    public async Task<MessagingAnalytics> GetAnalyticsAsync(CancellationToken cancellationToken)
    {
        var messages = await dbContext.Messages.AsNoTracking().ToListAsync(cancellationToken);
        var conversations = await dbContext.MessageConversations.AsNoTracking().ToListAsync(cancellationToken);
        var reports = await dbContext.MessageReports.AsNoTracking().ToListAsync(cancellationToken);
        var since = DateTimeOffset.UtcNow.AddDays(-30).Date;
        var messageTrends = messages
            .Where(m => m.CreatedAtUtc.Date >= since)
            .GroupBy(m => m.CreatedAtUtc.Date.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .Select(g => new MessagingTrendPoint(g.Key, g.Count()))
            .ToList();
        var conversationTrends = conversations
            .Where(c => c.CreatedAtUtc.Date >= since)
            .GroupBy(c => c.CreatedAtUtc.Date.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .Select(g => new MessagingTrendPoint(g.Key, g.Count()))
            .ToList();
        var unread = await dbContext.MessageParticipants.CountAsync(p => p.LastReadAtUtc == null || p.LastReadAtUtc < p.Conversation.LastMessageAtUtc, cancellationToken);
        var reasonBreakdown = reports.GroupBy(r => r.Reason.ToString()).ToDictionary(g => g.Key, g => g.Count());
        var statusBreakdown = reports.GroupBy(r => r.Status.ToString()).ToDictionary(g => g.Key, g => g.Count());
        var avg = conversations.Count == 0 ? 0 : (double)messages.Count / conversations.Count;
        return new MessagingAnalytics(messageTrends, conversationTrends, messages.Count, conversations.Count, unread, reasonBreakdown, statusBreakdown, avg);
    }

    public async Task<byte[]> ExportReportsAsync(MessageReportStatus? status, CancellationToken cancellationToken)
    {
        var query = dbContext.MessageReports.AsNoTracking().Include(r => r.Reporter).AsQueryable();
        if (status is MessageReportStatus value) query = query.Where(r => r.Status == value);
        var rows = await query.OrderByDescending(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ReportId,Reporter,ConversationId,MessageId,Reason,Status,CreatedAt,ReviewedAt,Notes");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                r.Id,
                Csv(r.Reporter != null ? r.Reporter.FirstName + " " + r.Reporter.LastName : r.ReporterUserId.ToString()),
                r.ConversationId,
                r.MessageId?.ToString() ?? "",
                r.Reason,
                r.Status,
                r.CreatedAtUtc.ToString("o"),
                r.ReviewedAtUtc?.ToString("o") ?? "",
                Csv(r.ResolutionNotes ?? "")));
        }
        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    public async Task<MessageReportPage> ListReportsAsync(MessageReportStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.MessageReports.AsNoTracking().Include(r => r.Reporter).AsQueryable();
        if (status is MessageReportStatus value) query = query.Where(r => r.Status == value);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(r => r.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new MessageReportItem(
                r.Id, r.ReporterUserId, r.Reporter.FirstName + " " + r.Reporter.LastName,
                r.ConversationId, r.MessageId, r.Reason, r.Details, r.Status, r.ResolutionNotes, r.ReviewedAtUtc, r.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return new MessageReportPage(items, page, pageSize, totalCount);
    }

    public async Task ReviewReportAsync(Guid moderatorId, Guid reportId, MessageReportStatus decision, string? notes, CancellationToken cancellationToken)
    {
        var report = await dbContext.MessageReports.SingleOrDefaultAsync(r => r.Id == reportId, cancellationToken)
            ?? throw new MessagingException("Report not found.", StatusCodes.Status404NotFound);
        report.Status = decision;
        report.ReviewedByUserId = moderatorId;
        report.ReviewedAtUtc = DateTimeOffset.UtcNow;
        report.ResolutionNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed record AdminConversationItem(Guid Id, ConversationKind Kind, string? Subject,
    DateTimeOffset CreatedAtUtc, DateTimeOffset LastMessageAtUtc, IReadOnlyList<string> Participants, int MessageCount);

public sealed record AdminConversationPage(IReadOnlyList<AdminConversationItem> Items, int Page, int PageSize, int TotalCount);

public sealed record MessageReportItem(Guid Id, Guid ReporterUserId, string ReporterName, Guid ConversationId,
    Guid? MessageId, MessageReportReason Reason, string Details, MessageReportStatus Status,
    string? ResolutionNotes, DateTimeOffset? ReviewedAtUtc, DateTimeOffset CreatedAtUtc);

public sealed record MessageReportPage(IReadOnlyList<MessageReportItem> Items, int Page, int PageSize, int TotalCount);

public sealed record MessagingSummary(int TotalMessages, int ActiveConversations, int MessagesToday, int UnreadMessages, int FailedDeliveries, int ReportedMessages);

public sealed record MessagingAnalytics(
    IReadOnlyList<MessagingTrendPoint> MessageTrends,
    IReadOnlyList<MessagingTrendPoint> ConversationTrends,
    int TotalMessages,
    int TotalConversations,
    int UnreadMessages,
    IReadOnlyDictionary<string, int> ReportReasonBreakdown,
    IReadOnlyDictionary<string, int> ReportStatusBreakdown,
    double AverageMessagesPerConversation);

public sealed record MessagingTrendPoint(string Date, int Count);