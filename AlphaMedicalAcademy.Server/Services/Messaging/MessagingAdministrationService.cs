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

    public async Task<MessageReportPage> ListReportsAsync(MessageReportStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.MessageReports.AsNoTracking().AsQueryable();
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