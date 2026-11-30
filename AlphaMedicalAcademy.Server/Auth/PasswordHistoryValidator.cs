using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Auth;

public sealed class PasswordHistoryValidator(ApplicationDbContext dbContext) : IPasswordValidator<ApplicationUser>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager,
        ApplicationUser user, string? password)
    {
        if (string.IsNullOrEmpty(password))
            return IdentityResult.Failed(new IdentityError { Code = "PasswordRequired", Description = "A password is required." });

        var recentHashes = await dbContext.PasswordHistories.AsNoTracking()
            .Where(history => history.UserId == user.Id)
            .OrderByDescending(history => history.CreatedAtUtc)
            .Take(5)
            .Select(history => history.PasswordHash)
            .ToListAsync();

        foreach (var hash in recentHashes)
        {
            if (!string.IsNullOrWhiteSpace(hash) && manager.PasswordHasher.VerifyHashedPassword(user, hash, password)
                is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "PasswordHistory",
                    Description = "Choose a password that you have not used in your previous five passwords."
                });
            }
        }

        return IdentityResult.Success;
    }
}
