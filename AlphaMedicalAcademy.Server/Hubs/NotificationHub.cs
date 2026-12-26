using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Hubs;

[Authorize]
public sealed class NotificationHub(ApplicationDbContext dbContext) : Hub
{
    public static string UserGroup(Guid userId) => $"notifications:user:{userId}";

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        if (userId is Guid id)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(id));
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();
        if (userId is Guid id)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroup(id));
        }
        await base.OnDisconnectedAsync(exception);
    }

    private Guid? GetUserId() =>
        Guid.TryParse(Context.User?.FindFirstValue("sub") ?? Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}