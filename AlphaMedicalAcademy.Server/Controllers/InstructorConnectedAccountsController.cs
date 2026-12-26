using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/settings")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorConnectedAccountsController(
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ControllerBase
{
    private bool TryGetUserId(out Guid userId)
    {
        var idClaim = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContextAccessor.HttpContext?.User.FindFirstValue("sub");
        return Guid.TryParse(idClaim, out userId);
    }

    [HttpGet("connections")]
    public async Task<IActionResult> GetConnectedAccounts(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        var logins = await dbContext.UserLogins
            .Where(l => l.UserId == userId)
            .Select(l => new
            {
                l.LoginProvider,
                l.ProviderKey,
                l.ProviderDisplayName
            })
            .ToListAsync(cancellationToken);
        
        // Also get OAuth connections if we have a separate table for them
        var oauthConnections = await dbContext.UserTokens
            .Where(t => t.UserId == userId && t.Name.StartsWith("oauth_"))
            .Select(t => new
            {
                Provider = t.Name.Replace("oauth_", ""),
                t.Value
            })
            .ToListAsync(cancellationToken);
        
        var connections = new List<object>();
        
        foreach (var login in logins)
        {
            connections.Add(new
            {
                Provider = login.LoginProvider,
                ProviderDisplayName = login.ProviderDisplayName,
                IsConnected = true,
                ConnectedAt = DateTimeOffset.UtcNow // We don't store this, so using current time
            });
        }
        
        // Add known providers that aren't connected
        var knownProviders = new[] { "Google", "Microsoft", "GitHub", "Facebook" };
        foreach (var provider in knownProviders)
        {
            if (!connections.Any(c => ((dynamic)c).Provider.Equals(provider, StringComparison.OrdinalIgnoreCase)))
            {
                connections.Add(new
                {
                    Provider = provider,
                    ProviderDisplayName = provider,
                    IsConnected = false,
                    ConnectedAt = (DateTimeOffset?)null
                });
            }
        }
        
        return Ok(connections);
    }

    [HttpDelete("connections/{provider}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DisconnectAccount(string provider, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        
        // Check if this is the only login method
        var loginCount = await dbContext.UserLogins.CountAsync(l => l.UserId == userId, cancellationToken);
        var hasPassword = await dbContext.Users
            .Where(u => u.Id == userId)
            .Select(u => u.PasswordHash != null)
            .FirstOrDefaultAsync(cancellationToken);
        
        if (loginCount <= 1 && !hasPassword)
        {
            return BadRequest(new ProblemDetails 
            { 
                Status = 400, 
                Title = "Cannot disconnect the only authentication method. Set a password first." 
            });
        }
        
        var login = await dbContext.UserLogins
            .FirstOrDefaultAsync(l => l.UserId == userId && l.LoginProvider == provider, cancellationToken);
        
        if (login is null) return NotFound();
        
        dbContext.UserLogins.Remove(login);
        
        // Also remove OAuth tokens
        var tokens = await dbContext.UserTokens
            .Where(t => t.UserId == userId && t.Name.StartsWith($"oauth_{provider.ToLowerInvariant()}_"))
            .ToListAsync(cancellationToken);
        dbContext.UserTokens.RemoveRange(tokens);
        
        await dbContext.SaveChangesAsync(cancellationToken);
        
        return NoContent();
    }
}