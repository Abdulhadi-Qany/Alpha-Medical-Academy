using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Hubs;

[Authorize]
public sealed class MessagingHub(ApplicationDbContext dbContext) : Hub
{
    public static string UserGroup(Guid userId) => $"user:{userId}";
    public static string ConversationGroup(Guid conversationId) => $"conversation:{conversationId}";

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        if (userId is Guid id)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(id));
        }
        await base.OnConnectedAsync();
    }

    public async Task JoinConversation(Guid conversationId)
    {
        var userId = GetUserId();
        if (userId is not Guid id) return;
        var isParticipant = await dbContext.MessageParticipants.AsNoTracking()
            .AnyAsync(p => p.ConversationId == conversationId && p.UserId == id);
        if (isParticipant)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, ConversationGroup(conversationId));
        }
    }

    public async Task LeaveConversation(Guid conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ConversationGroup(conversationId));
    }

    private Guid? GetUserId() =>
        Guid.TryParse(Context.User?.FindFirstValue("sub") ?? Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}