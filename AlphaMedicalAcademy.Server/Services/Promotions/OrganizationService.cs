using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Promotions;

public sealed record OrganizationInput(string Name, OrganizationType Type, string? ContactEmail, int? AllocatedSeats);

public sealed class OrganizationService(ApplicationDbContext dbContext)
{
    public async Task<Organization> CreateAsync(OrganizationInput input, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            throw new InvalidOperationException("Organization name is required.");

        var organization = new Organization
        {
            Id = Guid.NewGuid(),
            Name = input.Name.Trim(),
            Type = input.Type,
            ContactEmail = input.ContactEmail?.Trim() ?? string.Empty,
            AllocatedSeats = input.AllocatedSeats is > 0 ? input.AllocatedSeats : null,
            Status = OrganizationStatus.Active,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.Organizations.Add(organization);
        await dbContext.SaveChangesAsync(cancellationToken);
        return organization;
    }

    public async Task AddCourseAsync(Guid organizationId, Guid courseId, CancellationToken cancellationToken)
    {
        var organization = await dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken)
            ?? throw new InvalidOperationException("Organization not found.");
        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken)
            ?? throw new InvalidOperationException("Course not found.");

        var exists = await dbContext.OrganizationCourses.AnyAsync(
            c => c.OrganizationId == organizationId && c.CourseId == courseId, cancellationToken);
        if (exists) return;

        dbContext.OrganizationCourses.Add(new OrganizationCourse
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CourseId = courseId
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<OrganizationMember> AllocateMemberAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken)
    {
        var organization = await dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken)
            ?? throw new InvalidOperationException("Organization not found.");
        if (organization.Status != OrganizationStatus.Active)
            throw new InvalidOperationException("This organization is not active.");

        var existing = await dbContext.OrganizationMembers
            .FirstOrDefaultAsync(m => m.OrganizationId == organizationId && m.StudentUserId == studentId, cancellationToken);
        if (existing is not null)
        {
            if (existing.Status == OrganizationMemberStatus.Active)
                throw new InvalidOperationException("This user is already a member of the organization.");
            existing.Status = OrganizationMemberStatus.Active;
            existing.JoinedAtUtc = DateTimeOffset.UtcNow;
            await EnrollInOrganizationCoursesAsync(organizationId, studentId, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return existing;
        }

        if (organization.AllocatedSeats is { } seats)
        {
            var activeMembers = await dbContext.OrganizationMembers.CountAsync(
                m => m.OrganizationId == organizationId && m.Status == OrganizationMemberStatus.Active, cancellationToken);
            if (activeMembers >= seats)
                throw new InvalidOperationException("This organization has no remaining seats.");
        }

        var member = new OrganizationMember
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            StudentUserId = studentId,
            Status = OrganizationMemberStatus.Active,
            JoinedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.OrganizationMembers.Add(member);
        await EnrollInOrganizationCoursesAsync(organizationId, studentId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return member;
    }

    public async Task RevokeMemberAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken)
    {
        var member = await dbContext.OrganizationMembers
            .FirstOrDefaultAsync(m => m.OrganizationId == organizationId && m.StudentUserId == studentId, cancellationToken)
            ?? throw new InvalidOperationException("Membership not found.");
        member.Status = OrganizationMemberStatus.Revoked;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationMember>> GetMembersAsync(Guid organizationId, CancellationToken cancellationToken)
        => await dbContext.OrganizationMembers.AsNoTracking()
            .Include(m => m.Student)
            .Where(m => m.OrganizationId == organizationId)
            .OrderBy(m => m.JoinedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Organization>> ListAsync(CancellationToken cancellationToken)
        => await dbContext.Organizations.AsNoTracking().OrderBy(o => o.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Organization>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken)
        => await dbContext.Organizations.AsNoTracking()
            .Where(o => o.Members.Any(m => m.StudentUserId == studentId && m.Status == OrganizationMemberStatus.Active))
            .OrderBy(o => o.Name)
            .ToListAsync(cancellationToken);

    public async Task<object> GetReportAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var organization = await dbContext.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == organizationId, cancellationToken)
            ?? throw new InvalidOperationException("Organization not found.");

        var members = await dbContext.OrganizationMembers.AsNoTracking()
            .Where(m => m.OrganizationId == organizationId)
            .Select(m => m.Status)
            .ToListAsync(cancellationToken);
        var courseCount = await dbContext.OrganizationCourses.AsNoTracking()
            .CountAsync(c => c.OrganizationId == organizationId, cancellationToken);
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .CountAsync(e => e.Method == EnrollmentMethod.InstitutionSponsored
                && dbContext.OrganizationCourses.Any(c => c.OrganizationId == organizationId && c.CourseId == e.CourseId),
                cancellationToken);

        return new
        {
            organization.Id,
            organization.Name,
            type = organization.Type.ToString(),
            status = organization.Status.ToString(),
            organization.AllocatedSeats,
            totalMembers = members.Count,
            activeMembers = members.Count(m => m == OrganizationMemberStatus.Active),
            revokedMembers = members.Count(m => m == OrganizationMemberStatus.Revoked),
            courseCount,
            enrollments
        };
    }

    private async Task EnrollInOrganizationCoursesAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.OrganizationCourses.AsNoTracking()
            .Where(c => c.OrganizationId == organizationId)
            .Select(c => c.CourseId)
            .ToListAsync(cancellationToken);
        if (courseIds.Count == 0) return;

        var enrolled = await dbContext.Enrollments
            .Where(e => e.StudentUserId == studentId && courseIds.Contains(e.CourseId))
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken);
        var enrolledSet = enrolled.ToHashSet();
        var now = DateTimeOffset.UtcNow;

        foreach (var courseId in courseIds)
        {
            if (enrolledSet.Contains(courseId)) continue;
            var course = await dbContext.Courses.AsNoTracking()
                .SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
            dbContext.Enrollments.Add(new Enrollment
            {
                Id = Guid.NewGuid(),
                StudentUserId = studentId,
                CourseId = courseId,
                Status = EnrollmentStatus.Active,
                Method = EnrollmentMethod.InstitutionSponsored,
                EnrolledAtUtc = now,
                ActivatedAtUtc = now,
                AmountPaid = 0m,
                CourseVersion = course?.Version ?? "1.0",
                TermsAccepted = true,
                TermsAcceptedAtUtc = now,
                TransactionReference = $"ORG-{studentId}"
            });
        }
    }
}