using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Auth;

public sealed class ScopedCourseAuthorizationRequirement : IAuthorizationRequirement
{
    public string Permission { get; }

    public ScopedCourseAuthorizationRequirement(string permission)
    {
        Permission = permission;
    }
}

public sealed class ScopedCourseAuthorizationHandler(
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor)
    : AuthorizationHandler<ScopedCourseAuthorizationRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ScopedCourseAuthorizationRequirement requirement)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return;
        }

        var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return;
        }

        var courseId = GetCourseIdFromRoute(httpContext);
        if (courseId is null)
        {
            return;
        }

        var hasPermission = await HasCoursePermissionAsync(userId, courseId.Value, requirement.Permission, context.User);
        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }

    private static Guid? GetCourseIdFromRoute(HttpContext httpContext)
    {
        var routeData = httpContext.GetRouteData();
        if (routeData?.Values.TryGetValue("courseId", out var courseIdObj) == true
            && Guid.TryParse(courseIdObj?.ToString(), out var courseId))
        {
            return courseId;
        }
        if (routeData?.Values.TryGetValue("id", out var idObj) == true
            && Guid.TryParse(idObj?.ToString(), out var id))
        {
            return id;
        }
        return null;
    }

    private async Task<bool> HasCoursePermissionAsync(Guid userId, Guid courseId, string permission, ClaimsPrincipal user)
    {
        var hasDirectPermission = user.HasClaim(PermissionCatalog.ClaimType, permission);
        if (hasDirectPermission)
        {
            return true;
        }

        var isCourseInstructor = await dbContext.CourseInstructors
            .AnyAsync(ci => ci.CourseId == courseId && ci.InstructorUserId == userId);

        if (!isCourseInstructor)
        {
            return false;
        }

        var instructorRoleClaim = user.FindFirstValue("instructor_role");
        if (permission.StartsWith("courses.", StringComparison.Ordinal)
            || permission.StartsWith("lessons.", StringComparison.Ordinal)
            || permission.StartsWith("assessments.", StringComparison.Ordinal)
            || permission.StartsWith("assignments.", StringComparison.Ordinal)
            || permission.StartsWith("enrollments.", StringComparison.Ordinal))
        {
            var requiredInstructorRole = permission switch
            {
                var p when p.Contains(".manage") || p.Contains(".delete") || p.Contains(".publish") || p.Contains(".archive") => InstructorRole.Primary,
                var p when p.Contains(".edit") || p.Contains(".create") || p.Contains(".approve") || p.Contains(".reject") => InstructorRole.Primary,
                var p when p.Contains(".view") => InstructorRole.CoInstructor,
                _ => InstructorRole.Primary
            };

            var actualRole = await dbContext.CourseInstructors
                .Where(ci => ci.CourseId == courseId && ci.InstructorUserId == userId)
                .Select(ci => ci.Role)
                .FirstOrDefaultAsync();

            return actualRole >= requiredInstructorRole;
        }

        return false;
    }
}