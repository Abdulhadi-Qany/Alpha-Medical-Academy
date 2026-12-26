using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Messaging;

public sealed class MessagingService(
    ApplicationDbContext dbContext,
    MessagingAccessService access,
    IOptions<MessagingOptions> options,
    IHubContext<MessagingHub> hub,
    Services.Notifications.INotificationService? notifications = null)
{
    private MessagingOptions Options => options.Value;

    public async Task<ConversationPage> ListConversationsAsync(MessagingActor actor, bool archived, string? search,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.MessageParticipants.AsNoTracking()
            .Where(p => p.UserId == actor.UserId && p.IsArchived == archived);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                (p.Conversation.Subject != null && p.Conversation.Subject.Contains(term))
                || p.Conversation.Messages.Any(m => m.Body.Contains(term))
                || p.Conversation.Participants.Any(other => other.UserId != actor.UserId
                    && (other.User.FirstName + " " + other.User.LastName).Contains(term)));
        }

        var ordered = query.OrderByDescending(p => p.Conversation.LastMessageAtUtc);
        var totalCount = await ordered.CountAsync(cancellationToken);

        var participants = await ordered.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.ConversationId,
                p.IsArchived,
                p.LastReadAtUtc,
                Conversation = new
                {
                    p.Conversation.Id,
                    p.Conversation.Kind,
                    p.Conversation.Subject,
                    p.Conversation.CreatedAtUtc,
                    p.Conversation.LastMessageAtUtc
                },
                Others = p.Conversation.Participants.Where(o => o.UserId != actor.UserId)
                    .Select(o => new { o.UserId, Name = o.User.FirstName + " " + o.User.LastName })
                    .ToList(),
                LastMessage = p.Conversation.Messages.OrderByDescending(m => m.CreatedAtUtc)
                    .Select(m => new { m.Body, m.Status, m.CreatedAtUtc })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var items = new List<ConversationListItem>();
        foreach (var p in participants)
        {
            var other = p.Others.FirstOrDefault();
            var unread = await dbContext.Messages.AsNoTracking().CountAsync(
                m => m.ConversationId == p.ConversationId && m.SenderUserId != actor.UserId
                    && (p.LastReadAtUtc == null || m.CreatedAtUtc > p.LastReadAtUtc), cancellationToken);
            var preview = p.LastMessage is null ? null
                : p.LastMessage.Status == MessageStatus.Retracted ? "[message retracted]" : Preview(p.LastMessage.Body);
            items.Add(new ConversationListItem(
                p.Conversation.Id, p.Conversation.Kind, p.Conversation.Subject,
                other?.UserId ?? Guid.Empty, other?.Name ?? "Conversation",
                preview, p.LastMessage?.CreatedAtUtc ?? p.Conversation.LastMessageAtUtc,
                unread, p.IsArchived, p.Conversation.CreatedAtUtc));
        }

        return new ConversationPage(items, page, pageSize, totalCount);
    }

    public async Task<ConversationDetail> CreateConversationAsync(MessagingActor actor, CreateConversationInput input, CancellationToken cancellationToken)
    {
        if (input.RecipientUserId == actor.UserId)
            throw new MessagingException("You cannot start a conversation with yourself.", StatusCodes.Status400BadRequest);
        if (input.Kind == ConversationKind.Support && !actor.CanManage)
            throw new MessagingException("Only support staff can open support conversations.", StatusCodes.Status403Forbidden);

        var recipientExists = await dbContext.Users.AsNoTracking().AnyAsync(u => u.Id == input.RecipientUserId, cancellationToken);
        if (!recipientExists) throw new MessagingException("Recipient not found.", StatusCodes.Status404NotFound);

        if (input.CourseId is Guid courseId)
        {
            var actorCanManage = await access.InstructorCourseIdsAsync(actor.UserId, cancellationToken);
            if (!actorCanManage.Contains(courseId))
                throw new MessagingException("You are not authorized to communicate in this course.", StatusCodes.Status403Forbidden);
            var recipientEnrolled = await dbContext.Enrollments.AsNoTracking()
                .AnyAsync(e => e.CourseId == courseId
                    && e.StudentUserId == input.RecipientUserId
                    && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed),
                    cancellationToken);
            if (!recipientEnrolled)
                throw new MessagingException("The recipient is not enrolled in the selected course.", StatusCodes.Status403Forbidden);
        }

        if (input.Kind == ConversationKind.Direct && !actor.CanManage
            && !await access.CanMessageAsync(actor.UserId, input.RecipientUserId, cancellationToken))
        {
            throw new MessagingException("You are not permitted to message this person based on academy policy.", StatusCodes.Status403Forbidden);
        }

        var existingId = await dbContext.MessageConversations.AsNoTracking()
            .Where(c => c.Kind == input.Kind
                && c.CourseId == input.CourseId
                && c.Participants.Any(p => p.UserId == actor.UserId)
                && c.Participants.Any(p => p.UserId == input.RecipientUserId))
            .Select(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingId != Guid.Empty)
        {
            return await GetConversationAsync(actor, existingId, 50, null, cancellationToken, markRead: false);
        }

        var now = DateTimeOffset.UtcNow;
        var conversation = new MessageConversation
        {
            Id = Guid.NewGuid(),
            Kind = input.Kind,
            Subject = string.IsNullOrWhiteSpace(input.Subject) ? null : input.Subject.Trim(),
            CreatedByUserId = actor.UserId,
            CourseId = input.CourseId,
            CreatedAtUtc = now,
            LastMessageAtUtc = now
        };
        dbContext.MessageConversations.Add(conversation);
        dbContext.MessageParticipants.Add(new MessageParticipant { Id = Guid.NewGuid(), ConversationId = conversation.Id, UserId = actor.UserId, JoinedAtUtc = now });
        dbContext.MessageParticipants.Add(new MessageParticipant { Id = Guid.NewGuid(), ConversationId = conversation.Id, UserId = input.RecipientUserId, JoinedAtUtc = now });
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetConversationAsync(actor, conversation.Id, 50, null, cancellationToken, markRead: false);
    }

    public async Task<ConversationDetail> GetConversationAsync(MessagingActor actor, Guid id, int pageSize, DateTimeOffset? before,
        CancellationToken cancellationToken, bool markRead = true)
    {
        var conversation = await dbContext.MessageConversations.AsNoTracking()
            .Include(c => c.Participants).ThenInclude(p => p.User)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);

        var viewer = conversation.Participants.FirstOrDefault(p => p.UserId == actor.UserId);
        var canManage = actor.CanManage;
        if (viewer is null && !canManage)
            throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);

        if (markRead && viewer is not null)
        {
            await MarkReadAsync(actor, id, cancellationToken);
        }

        var query = dbContext.Messages.AsNoTracking()
            .Where(m => m.ConversationId == id)
            .OrderByDescending(m => m.CreatedAtUtc)
            .AsQueryable();
        if (before is DateTimeOffset cursor) query = query.Where(m => m.CreatedAtUtc < cursor);

        var messages = await query.Take(pageSize + 1)
            .Select(m => new
            {
                m.Id,
                m.ConversationId,
                m.SenderUserId,
                SenderName = m.Sender.FirstName + " " + m.Sender.LastName,
                m.Body,
                m.Status,
                m.CreatedAtUtc,
                m.EditedAtUtc,
                m.RetractedAtUtc
            })
            .ToListAsync(cancellationToken);

        var hasMore = messages.Count > pageSize;
        var pageMessages = hasMore ? messages.Take(pageSize).ToList() : messages;
        pageMessages.Reverse();

        var otherParticipant = conversation.Participants.FirstOrDefault(p => p.UserId != actor.UserId);
        var otherReadAt = otherParticipant?.LastReadAtUtc;

        var attachmentMap = await LoadAttachmentsAsync(pageMessages.Select(m => m.Id).ToList(), cancellationToken);

        var messageViews = pageMessages.Select(m =>
        {
            var canEdit = m.SenderUserId == actor.UserId && m.Status != MessageStatus.Retracted
                && DateTimeOffset.UtcNow - m.CreatedAtUtc <= TimeSpan.FromMinutes(Options.EditWindowMinutes);
            var canRetract = m.Status != MessageStatus.Retracted
                && (m.SenderUserId == actor.UserId && DateTimeOffset.UtcNow - m.CreatedAtUtc <= TimeSpan.FromMinutes(Options.EditWindowMinutes) || canManage);
            return new MessageView(
                m.Id, m.ConversationId, m.SenderUserId, m.SenderName,
                m.Status == MessageStatus.Retracted ? "[message retracted]" : m.Body,
                m.Status,
                otherReadAt != null && otherReadAt >= m.CreatedAtUtc,
                canEdit, canRetract, m.CreatedAtUtc, m.EditedAtUtc,
                m.Status == MessageStatus.Retracted ? new List<MessageAttachmentView>() : attachmentMap.GetValueOrDefault(m.Id) ?? new List<MessageAttachmentView>());
        }).ToList();

        var otherParticipantIds = conversation.Participants.Where(p => p.UserId != actor.UserId).Select(p => p.UserId).ToList();
        var blockedPairs = await dbContext.MessageBlocks.AsNoTracking()
            .Where(b => b.BlockerUserId == actor.UserId && otherParticipantIds.Contains(b.BlockedUserId)
                || b.BlockedUserId == actor.UserId && otherParticipantIds.Contains(b.BlockerUserId))
            .Select(b => new { b.BlockerUserId, b.BlockedUserId })
            .ToListAsync(cancellationToken);
        var blockedOtherIds = blockedPairs.Select(b => b.BlockerUserId == actor.UserId ? b.BlockedUserId : b.BlockerUserId).ToHashSet();

        var participantViews = conversation.Participants
            .Where(p => p.UserId != actor.UserId || canManage)
            .Select(p => new ConversationParticipantView(p.UserId, $"{p.User.FirstName} {p.User.LastName}".Trim(),
                blockedOtherIds.Contains(p.UserId)))
            .ToList();

        return new ConversationDetail(conversation.Id, conversation.Kind, conversation.Subject,
            viewer?.IsArchived ?? false, participantViews, messageViews, hasMore);
    }

    public async Task<MessageView> SendMessageAsync(MessagingActor actor, Guid id, SendMessageInput input, CancellationToken cancellationToken)
    {
        var conversation = await dbContext.MessageConversations.AsNoTracking()
            .Include(c => c.Participants)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);
        if (!conversation.Participants.Any(p => p.UserId == actor.UserId) && !actor.CanManage)
            throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);

        var body = (input.Body ?? string.Empty).Trim();
        if (body.Length == 0 && (input.Attachments is null || input.Attachments.Count == 0))
            throw new MessagingException("A message must contain text or an attachment.", StatusCodes.Status400BadRequest);
        if (body.Length > 20000) throw new MessagingException("Message text must be 20000 characters or fewer.", StatusCodes.Status400BadRequest);

        var recipients = conversation.Participants.Where(p => p.UserId != actor.UserId).ToList();
        foreach (var recipient in recipients)
        {
            if (await access.IsBlockedAsync(actor.UserId, recipient.UserId, cancellationToken))
                throw new MessagingException("You cannot message this person because the conversation is blocked.", StatusCodes.Status403Forbidden);
        }

        await EnsureRateLimitAsync(actor.UserId, body, cancellationToken);
        var attachments = ValidateAttachments(input.Attachments);

        var now = DateTimeOffset.UtcNow;
        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = id,
            SenderUserId = actor.UserId,
            Body = body,
            Status = MessageStatus.Sent,
            CreatedAtUtc = now
        };
        dbContext.Messages.Add(message);
        AddAttachments(message.Id, actor.UserId, attachments, now);

        conversation.LastMessageAtUtc = now;
        if (notifications is not null)
        {
            foreach (var participant in conversation.Participants.Where(p => p.UserId != actor.UserId))
            {
                await notifications.NotifyAsync(participant.UserId, NotificationCategory.Message,
                    $"New message from {actor.DisplayName}", Preview(body, 120),
                    link: $"/messages?conversationId={id}", type: "Message",
                    dedupeKey: $"message:{message.Id}:{participant.UserId}", channels: [],
                    cancellationToken: cancellationToken);
            }
        }
        else
        {
            foreach (var participant in conversation.Participants.Where(p => p.UserId != actor.UserId))
            {
                dbContext.InAppNotifications.Add(new InAppNotification
                {
                    Id = Guid.NewGuid(),
                    RecipientUserId = participant.UserId,
                    Type = "Message",
                    Title = $"New message from {actor.DisplayName}",
                    Message = Preview(body, 120),
                    Link = $"/messages?conversationId={id}",
                    CreatedAtUtc = now
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var view = await BuildMessageViewAsync(actor, message.Id, cancellationToken);
        await hub.Clients.Group(MessagingHub.ConversationGroup(id)).SendAsync("messageReceived", view, cancellationToken);
        await hub.Clients.Group(MessagingHub.UserGroup(actor.UserId)).SendAsync("conversationUpdated", id, cancellationToken);
        foreach (var recipient in recipients)
        {
            if (notifications is null)
                await hub.Clients.Group(MessagingHub.UserGroup(recipient.UserId)).SendAsync("notificationReceived", cancellationToken);
            await hub.Clients.Group(MessagingHub.UserGroup(recipient.UserId)).SendAsync("conversationUpdated", id, cancellationToken);
        }

        return view;
    }

    public async Task<MessageView> EditMessageAsync(MessagingActor actor, Guid id, Guid messageId, EditMessageInput input, CancellationToken cancellationToken)
    {
        var message = await dbContext.Messages
            .SingleOrDefaultAsync(m => m.Id == messageId && m.ConversationId == id, cancellationToken)
            ?? throw new MessagingException("Message not found.", StatusCodes.Status404NotFound);
        if (message.SenderUserId != actor.UserId)
            throw new MessagingException("You can only edit your own messages.", StatusCodes.Status403Forbidden);
        if (message.Status == MessageStatus.Retracted)
            throw new MessagingException("Retracted messages cannot be edited.", StatusCodes.Status409Conflict);
        if (DateTimeOffset.UtcNow - message.CreatedAtUtc > TimeSpan.FromMinutes(Options.EditWindowMinutes))
            throw new MessagingException($"Messages can only be edited within {Options.EditWindowMinutes} minutes.", StatusCodes.Status409Conflict);

        var body = (input.Body ?? string.Empty).Trim();
        if (body.Length == 0 || body.Length > 20000)
            throw new MessagingException("Message text must be between 1 and 20000 characters.", StatusCodes.Status400BadRequest);

        message.Body = body;
        message.Status = MessageStatus.Edited;
        message.EditedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var view = await BuildMessageViewAsync(actor, message.Id, cancellationToken);
        await hub.Clients.Group(MessagingHub.ConversationGroup(id)).SendAsync("messageEdited", view, cancellationToken);
        return view;
    }

    public async Task RetractMessageAsync(MessagingActor actor, Guid id, Guid messageId, CancellationToken cancellationToken)
    {
        var message = await dbContext.Messages
            .Include(m => m.Conversation).ThenInclude(c => c.Participants)
            .SingleOrDefaultAsync(m => m.Id == messageId && m.ConversationId == id, cancellationToken)
            ?? throw new MessagingException("Message not found.", StatusCodes.Status404NotFound);
        var isAuthor = message.SenderUserId == actor.UserId;
        var withinWindow = DateTimeOffset.UtcNow - message.CreatedAtUtc <= TimeSpan.FromMinutes(Options.EditWindowMinutes);
        if (!isAuthor && !actor.CanManage)
            throw new MessagingException("You can only retract your own messages.", StatusCodes.Status403Forbidden);
        if (isAuthor && !withinWindow && !actor.CanManage)
            throw new MessagingException($"Messages can only be retracted within {Options.EditWindowMinutes} minutes.", StatusCodes.Status409Conflict);
        if (message.Status == MessageStatus.Retracted)
            throw new MessagingException("Message is already retracted.", StatusCodes.Status409Conflict);

        var attachments = await dbContext.MessageAttachments.Where(a => a.MessageId == messageId).ToListAsync(cancellationToken);
        dbContext.MessageAttachments.RemoveRange(attachments);
        message.Status = MessageStatus.Retracted;
        message.Body = string.Empty;
        message.RetractedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await hub.Clients.Group(MessagingHub.ConversationGroup(id)).SendAsync("messageRetracted", id, messageId, cancellationToken);
    }

    public async Task MarkReadAsync(MessagingActor actor, Guid id, CancellationToken cancellationToken)
    {
        var participant = await dbContext.MessageParticipants
            .SingleOrDefaultAsync(p => p.ConversationId == id && p.UserId == actor.UserId, cancellationToken);
        if (participant is null) throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);
        if (participant.LastReadAtUtc == null || participant.LastReadAtUtc < DateTimeOffset.UtcNow.AddMinutes(-1))
        {
            participant.LastReadAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task SetArchivedAsync(MessagingActor actor, Guid id, bool archived, CancellationToken cancellationToken)
    {
        var participant = await dbContext.MessageParticipants
            .SingleOrDefaultAsync(p => p.ConversationId == id && p.UserId == actor.UserId, cancellationToken)
            ?? throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);
        participant.IsArchived = archived;
        participant.ArchivedAtUtc = archived ? DateTimeOffset.UtcNow : null;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<UnreadCount> UnreadCountAsync(MessagingActor actor, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var count = await dbContext.MessageParticipants.AsNoTracking()
            .Where(p => p.UserId == actor.UserId)
            .Select(p => new { p.ConversationId, p.LastReadAtUtc })
            .ToListAsync(cancellationToken);

        var total = 0;
        foreach (var p in count)
        {
            total += await dbContext.Messages.AsNoTracking().CountAsync(
                m => m.ConversationId == p.ConversationId && m.SenderUserId != actor.UserId
                    && (p.LastReadAtUtc == null || m.CreatedAtUtc > p.LastReadAtUtc), cancellationToken);
        }
        return new UnreadCount(total);
    }

    public async Task BlockAsync(MessagingActor actor, Guid userId, CancellationToken cancellationToken)
    {
        if (userId == actor.UserId) throw new MessagingException("You cannot block yourself.", StatusCodes.Status400BadRequest);
        var exists = await dbContext.MessageBlocks.AsNoTracking().AnyAsync(b => b.BlockerUserId == actor.UserId && b.BlockedUserId == userId, cancellationToken);
        if (exists) return;
        dbContext.MessageBlocks.Add(new MessageBlock { Id = Guid.NewGuid(), BlockerUserId = actor.UserId, BlockedUserId = userId, CreatedAtUtc = DateTimeOffset.UtcNow });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UnblockAsync(MessagingActor actor, Guid userId, CancellationToken cancellationToken)
    {
        var block = await dbContext.MessageBlocks.SingleOrDefaultAsync(b => b.BlockerUserId == actor.UserId && b.BlockedUserId == userId, cancellationToken);
        if (block is null) throw new MessagingException("No block found.", StatusCodes.Status404NotFound);
        dbContext.MessageBlocks.Remove(block);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BlockView>> ListBlocksAsync(MessagingActor actor, CancellationToken cancellationToken)
    {
        return await dbContext.MessageBlocks.AsNoTracking()
            .Where(b => b.BlockerUserId == actor.UserId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .Select(b => new BlockView(b.Id, b.BlockedUserId, b.BlockedUser.FirstName + " " + b.BlockedUser.LastName, b.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task ReportAsync(MessagingActor actor, Guid id, Guid? messageId, MessageReportReason reason, string? details, CancellationToken cancellationToken)
    {
        var isParticipant = await access.IsParticipantAsync(id, actor.UserId, cancellationToken);
        if (!isParticipant && !actor.CanManage)
            throw new MessagingException("Conversation not found.", StatusCodes.Status404NotFound);
        if (messageId is Guid mid)
        {
            var belongs = await dbContext.Messages.AsNoTracking().AnyAsync(m => m.Id == mid && m.ConversationId == id, cancellationToken);
            if (!belongs) throw new MessagingException("Message not found in this conversation.", StatusCodes.Status404NotFound);
        }

        var trimmed = (details ?? string.Empty).Trim();
        if (trimmed.Length > 2000) throw new MessagingException("Report details must be 2000 characters or fewer.", StatusCodes.Status400BadRequest);

        dbContext.MessageReports.Add(new MessageReport
        {
            Id = Guid.NewGuid(),
            ReporterUserId = actor.UserId,
            ConversationId = id,
            MessageId = messageId,
            Reason = reason,
            Details = trimmed,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureRateLimitAsync(Guid userId, string body, CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow.AddMinutes(-1);
        var recent = await dbContext.Messages.AsNoTracking()
            .CountAsync(m => m.SenderUserId == userId && m.CreatedAtUtc >= since, cancellationToken);
        if (recent >= Options.MaxMessagesPerMinute)
            throw new MessagingException("You are sending messages too quickly. Please wait a moment.", StatusCodes.Status429TooManyRequests);

        if (body.Length >= 8)
        {
            var duplicate = await dbContext.Messages.AsNoTracking().AnyAsync(
                m => m.SenderUserId == userId && m.CreatedAtUtc >= since && m.Body == body, cancellationToken);
            if (duplicate)
                throw new MessagingException("You already sent this exact message moments ago.", StatusCodes.Status409Conflict);
        }
    }

    private async Task<MessageView> BuildMessageViewAsync(MessagingActor actor, Guid messageId, CancellationToken cancellationToken)
    {
        var message = await dbContext.Messages.AsNoTracking()
            .Include(m => m.Sender)
            .Include(m => m.Conversation).ThenInclude(c => c.Participants)
            .SingleAsync(m => m.Id == messageId, cancellationToken);
        var other = message.Conversation.Participants.FirstOrDefault(p => p.UserId != actor.UserId);
        var otherReadAt = other?.LastReadAtUtc;
        var canManage = actor.CanManage;
        var canEdit = message.SenderUserId == actor.UserId && message.Status != MessageStatus.Retracted
            && DateTimeOffset.UtcNow - message.CreatedAtUtc <= TimeSpan.FromMinutes(Options.EditWindowMinutes);
        var canRetract = message.Status != MessageStatus.Retracted
            && ((message.SenderUserId == actor.UserId && DateTimeOffset.UtcNow - message.CreatedAtUtc <= TimeSpan.FromMinutes(Options.EditWindowMinutes)) || canManage);
        var attachments = await LoadAttachmentsAsync(new[] { messageId }, cancellationToken);
        return new MessageView(
            message.Id, message.ConversationId, message.SenderUserId,
            $"{message.Sender.FirstName} {message.Sender.LastName}".Trim(),
            message.Status == MessageStatus.Retracted ? "[message retracted]" : message.Body,
            message.Status,
            otherReadAt != null && otherReadAt >= message.CreatedAtUtc,
            canEdit, canRetract, message.CreatedAtUtc, message.EditedAtUtc,
            message.Status == MessageStatus.Retracted ? new List<MessageAttachmentView>() : attachments.GetValueOrDefault(messageId) ?? new List<MessageAttachmentView>());
    }

    private async Task<Dictionary<Guid, List<MessageAttachmentView>>> LoadAttachmentsAsync(IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, List<MessageAttachmentView>>();
        if (messageIds.Count == 0) return result;
        var rows = await dbContext.MessageAttachments.AsNoTracking()
            .Where(a => messageIds.Contains(a.MessageId))
            .Select(a => new { a.MessageId, View = new MessageAttachmentView(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.DataUrl) })
            .ToListAsync(cancellationToken);
        foreach (var group in rows.GroupBy(r => r.MessageId))
            result[group.Key] = group.Select(r => r.View).ToList();
        return result;
    }

    private void AddAttachments(Guid messageId, Guid uploaderId, IReadOnlyList<MessageAttachmentInput> attachments, DateTimeOffset now)
    {
        foreach (var attachment in attachments)
        {
            dbContext.MessageAttachments.Add(new MessageAttachment
            {
                Id = Guid.NewGuid(),
                MessageId = messageId,
                UploaderUserId = uploaderId,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                DataUrl = attachment.DataUrl,
                SizeBytes = attachment.DataUrl.Length,
                CreatedAtUtc = now
            });
        }
    }

    private IReadOnlyList<MessageAttachmentInput> ValidateAttachments(IReadOnlyList<MessageAttachmentInput>? attachments)
    {
        if (attachments is null || attachments.Count == 0) return Array.Empty<MessageAttachmentInput>();
        if (attachments.Count > Options.MaxAttachmentCount)
            throw new MessagingException($"A maximum of {Options.MaxAttachmentCount} attachments is allowed.", StatusCodes.Status400BadRequest);
        foreach (var attachment in attachments)
        {
            if (string.IsNullOrWhiteSpace(attachment.DataUrl) || !attachment.DataUrl.StartsWith("data:", StringComparison.Ordinal))
                throw new MessagingException("Attachments must be uploaded as data URLs.", StatusCodes.Status400BadRequest);
            if (attachment.DataUrl.Length > Options.MaxAttachmentBytes * 2 || attachment.DataUrl.Length > 4_000_000)
                throw new MessagingException($"Each attachment must be {Options.MaxAttachmentBytes / 1_000_000} MB or smaller.", StatusCodes.Status400BadRequest);
            if (string.IsNullOrWhiteSpace(attachment.FileName) || attachment.FileName.Length > 260)
                throw new MessagingException("Attachment file names must be between 1 and 260 characters.", StatusCodes.Status400BadRequest);
        }
        return attachments;
    }

    private static string Preview(string body, int max = 80) =>
        body.Length <= max ? body : body[..max] + "…";
}