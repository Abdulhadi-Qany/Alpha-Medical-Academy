using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Caching;
using AlphaMedicalAcademy.Server.Services.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/course-management")]
[Authorize(Roles = "SuperAdministrator,Instructor")]
public sealed class CourseManagementController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ICacheInvalidationService cacheInvalidation,
    IStorageProvider storageProvider) : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    [HttpGet]
    public async Task<IActionResult> GetCourses(
        [FromQuery] string? search,
        [FromQuery] CourseStatus? status,
        [FromQuery] CourseDifficulty? difficulty,
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? subcategoryId,
        [FromQuery] Guid? instructorId,
        [FromQuery] string? sortBy = "CreatedAtUtc",
        [FromQuery] string? sortDir = "desc",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");

        IQueryable<Course> query = dbContext.Courses.AsNoTracking()
            .Include(c => c.Instructor)
            .Include(c => c.ReviewedBy)
            .Include(c => c.Sections)
                .ThenInclude(s => s.Lessons)
            .Include(c => c.LearningObjectives)
            .Include(c => c.Prerequisites)
            .Include(c => c.Reviews);

        if (!isAdmin)
        {
            query = query.Where(c => c.InstructorUserId == userId || c.Instructors.Any(ci => ci.InstructorUserId == userId));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c => c.Title.ToLower().Contains(term) || c.ShortDescription.ToLower().Contains(term) || c.Slug.ToLower().Contains(term));
        }

        if (status.HasValue) query = query.Where(c => c.Status == status.Value);
        if (difficulty.HasValue) query = query.Where(c => c.Difficulty == difficulty.Value);

        if (departmentId.HasValue) query = query.Where(c => c.DepartmentId == departmentId.Value);

        if (categoryId.HasValue) query = query.Where(c => c.CategoryId == categoryId.Value);

        if (subcategoryId.HasValue) query = query.Where(c => c.SubcategoryId == subcategoryId.Value);

        if (instructorId.HasValue)
        {
            query = query.Where(c => c.InstructorUserId == instructorId.Value || c.Instructors.Any(ci => ci.InstructorUserId == instructorId.Value));
        }

        query = ApplySorting((IQueryable<Course>)query, sortBy, sortDir);

        var total = await query.CountAsync(cancellationToken);
        var courses = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var courseIds = courses.Select(c => c.Id).ToList();
        var studentCounts = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => courseIds.Contains(enrollment.CourseId))
            .GroupBy(enrollment => enrollment.CourseId)
            .Select(group => new { CourseId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.CourseId, item => item.Count, cancellationToken);

        var departmentIds = courses.Select(c => c.DepartmentId).Distinct().ToList();
        var categoryIds = courses.Select(c => c.CategoryId).Distinct().ToList();
        var subcategoryIds = courses
            .Where(c => c.SubcategoryId.HasValue)
            .Select(c => c.SubcategoryId!.Value)
            .Distinct()
            .ToList();
        var academicProgramIds = courses
            .Where(c => c.AcademicProgramId.HasValue)
            .Select(c => c.AcademicProgramId!.Value)
            .Distinct()
            .ToList();
        var courseTypeIds = courses
            .Where(c => c.CourseTypeEntityId.HasValue)
            .Select(c => c.CourseTypeEntityId!.Value)
            .Distinct()
            .ToList();

        var departmentNames = await dbContext.Departments.AsNoTracking()
            .Where(department => departmentIds.Contains(department.Id))
            .Select(department => new { department.Id, department.Name })
            .ToDictionaryAsync(department => department.Id, department => department.Name, cancellationToken);
        var categoryNames = await dbContext.CourseCategories.AsNoTracking()
            .Where(category => categoryIds.Contains(category.Id))
            .Select(category => new { category.Id, category.Name })
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);
        var subcategoryNames = await dbContext.CourseSubcategories.AsNoTracking()
            .Where(subcategory => subcategoryIds.Contains(subcategory.Id))
            .Select(subcategory => new { subcategory.Id, subcategory.Name })
            .ToDictionaryAsync(subcategory => subcategory.Id, subcategory => subcategory.Name, cancellationToken);
        var academicProgramNames = await dbContext.CourseAcademicPrograms.AsNoTracking()
            .Where(program => academicProgramIds.Contains(program.Id))
            .Select(program => new { program.Id, program.Name })
            .ToDictionaryAsync(program => program.Id, program => program.Name, cancellationToken);
        var courseTypeNames = await dbContext.CourseTypes.AsNoTracking()
            .Where(courseType => courseTypeIds.Contains(courseType.Id))
            .Select(courseType => new { courseType.Id, courseType.Name })
            .ToDictionaryAsync(courseType => courseType.Id, courseType => courseType.Name, cancellationToken);

        var items = courses.Select(c => new CourseListItemResponse(
            c.Id, c.Title, c.Slug, c.ShortDescription, c.ThumbnailUrl,
            departmentNames.GetValueOrDefault(c.DepartmentId, string.Empty),
            categoryNames.GetValueOrDefault(c.CategoryId, string.Empty),
            c.SubcategoryId.HasValue && subcategoryNames.TryGetValue(c.SubcategoryId.Value, out var subcategoryName)
                ? subcategoryName : null,
            c.AcademicProgramId.HasValue && academicProgramNames.TryGetValue(c.AcademicProgramId.Value, out var academicProgramName)
                ? academicProgramName : null,
            c.CourseTypeEntityId.HasValue && courseTypeNames.TryGetValue(c.CourseTypeEntityId.Value, out var courseTypeName)
                ? courseTypeName : null,
            c.Difficulty.ToString(), c.Language, c.DurationMinutes, c.Price, c.DiscountPrice,
            c.CertificateAvailable, c.Status.ToString(), c.IsEditLocked, c.Ownership.ToString(),
            c.Instructor != null ? $"{c.Instructor.FirstName} {c.Instructor.LastName}" : null,
            c.CreatedAtUtc, c.UpdatedAtUtc, c.PublishedAtUtc,
            c.RejectionReason,
            c.Instructors.Select(ci => new InstructorSummary(ci.InstructorUserId, $"{ci.Instructor.FirstName} {ci.Instructor.LastName}", ci.Role.ToString(), ci.IsCourseOwner)).ToList(),
            c.Sections.Count, c.Sections.SelectMany(s => s.Lessons).Count(),
            c.LearningObjectives.Count, c.Prerequisites.Count, c.Reviews.Count,
            studentCounts.GetValueOrDefault(c.Id),
            c.Visibility.ToString(), c.EnrollmentStartUtc, c.EnrollmentEndUtc,
            CalculateContentReadiness(c))).ToList();

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<CourseListItemResponse>(items, total, page, pageSize));
    }

    [HttpGet("statistics")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> GetStatistics(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");

        IQueryable<Course> query = dbContext.Courses.AsNoTracking();
        if (!isAdmin)
            query = query.Where(course => course.InstructorUserId == userId ||
                course.Instructors.Any(instructor => instructor.InstructorUserId == userId));

        var statistics = new CourseStatisticsResponse(
            await query.CountAsync(cancellationToken),
            await query.CountAsync(course => course.Status == CourseStatus.Published, cancellationToken),
            await query.CountAsync(course => course.Status == CourseStatus.Draft, cancellationToken),
            await query.CountAsync(course => course.Status == CourseStatus.PendingReview, cancellationToken),
            await query.CountAsync(course => course.Status == CourseStatus.Rejected, cancellationToken),
            await query.CountAsync(course => course.Status == CourseStatus.Archived, cancellationToken),
            await query.CountAsync(course => course.Status == CourseStatus.Approved, cancellationToken),
            await query.SumAsync(course => (int?)course.Instructors.Count, cancellationToken) ?? 0);
        return Ok(statistics);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCourse(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");

        var course = await dbContext.Courses.AsNoTracking()
            .Include(c => c.Department)
            .Include(c => c.Category)
            .Include(c => c.Subcategory)
            .Include(c => c.AcademicProgram)
            .Include(c => c.CourseType)
            .Include(c => c.Instructor)
            .Include(c => c.ReviewedBy)
            .Include(c => c.Instructors).ThenInclude(ci => ci.Instructor)
            .Include(c => c.LearningObjectives)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons)
            .Include(c => c.Prerequisites).ThenInclude(p => p.RequiredCourse)
            .Include(c => c.Reviews).ThenInclude(r => r.Student)
            .Include(c => c.StatusHistory).ThenInclude(h => h.ChangedBy)
            .Include(c => c.CompletionSettings)
            .Include(c => c.CurriculumItems)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId))
            return Forbid();

        return Ok(ToDetailResponse(course));
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> CreateCourse(CreateCourseRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (!request.DepartmentId.HasValue)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Department is required" });
        if (!request.CategoryId.HasValue)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Category is required" });

        if (await dbContext.Courses.AnyAsync(c => c.Slug == request.Slug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A course with this slug already exists" });

        var course = new Course
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Slug = request.Slug.Trim().ToLowerInvariant(),
            ShortDescription = request.ShortDescription.Trim(),
            FullDescription = request.FullDescription.Trim(),
            TargetAudience = string.IsNullOrWhiteSpace(request.TargetAudience) ? null : request.TargetAudience.Trim(),
            ThumbnailUrl = request.ThumbnailUrl,
            BannerUrl = request.BannerUrl,
            PromotionalVideoUrl = request.PromotionalVideoUrl,
            DepartmentId = request.DepartmentId.Value,
            CategoryId = request.CategoryId.Value,
            SubcategoryId = request.SubcategoryId,
            AcademicProgramId = request.AcademicProgramId,
            CourseTypeEntityId = request.CourseTypeId,
            InstructorUserId = userId,
            Ownership = request.Ownership,
            Difficulty = request.Difficulty,
            Language = string.IsNullOrWhiteSpace(request.Language) ? "en" : request.Language.Trim(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price,
            DiscountPrice = request.DiscountPrice,
            CertificateAvailable = request.CertificateAvailable,
            Status = CourseStatus.Draft,
            Visibility = request.Visibility,
            EnrollmentStartUtc = request.EnrollmentStartUtc,
            EnrollmentEndUtc = request.EnrollmentEndUtc,
            CourseStartUtc = request.CourseStartUtc,
            CourseEndUtc = request.CourseEndUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Courses.Add(course);

        if (request.LearningObjectives?.Count > 0)
        {
            var objectives = request.LearningObjectives
                .Where(o => !string.IsNullOrWhiteSpace(o))
                .Select((o, i) => new CourseLearningObjective
                {
                    Id = Guid.NewGuid(),
                    CourseId = course.Id,
                    Description = o.Trim(),
                    Position = i
                }).ToList();
            dbContext.CourseLearningObjectives.AddRange(objectives);
        }

        if (request.Prerequisites?.Count > 0)
        {
            var prerequisites = request.Prerequisites
                .Where(p => p.Type != PrerequisiteType.Course || p.RequiredCourseId.HasValue)
                .Select(p => new CoursePrerequisite
                {
                    Id = Guid.NewGuid(),
                    CourseId = course.Id,
                    Type = p.Type,
                    RequiredCourseId = p.RequiredCourseId,
                    RequiredCertification = p.RequiredCertification,
                    RequiredKnowledge = p.RequiredKnowledge,
                    IsMandatory = p.IsMandatory
                }).ToList();
            dbContext.CoursePrerequisites.AddRange(prerequisites);
        }

        dbContext.CourseInstructors.Add(new CourseInstructor
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            InstructorUserId = userId,
            Role = InstructorRole.Primary,
            IsCourseOwner = true,
            AssignedAtUtc = DateTimeOffset.UtcNow
        });

        if (request.CompletionSettings != null)
        {
            dbContext.CourseCompletionSettings.Add(new CourseCompletionSettings
            {
                Id = Guid.NewGuid(),
                CourseId = course.Id,
                RequireAllLessons = request.CompletionSettings.RequireAllLessons,
                RequireAllAssessments = request.CompletionSettings.RequireAllAssessments,
                PassingScorePercent = request.CompletionSettings.PassingScorePercent,
                RequireAttendance = request.CompletionSettings.RequireAttendance,
                MinimumAttendancePercent = request.CompletionSettings.MinimumAttendancePercent,
                CertificateEligible = request.CompletionSettings.CertificateEligible,
                CertificateTemplateId = request.CompletionSettings.CertificateTemplateId,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = CourseStatus.Draft,
            ToStatus = CourseStatus.Draft,
            Reason = "Course created",
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetCourse), new { id = course.Id }, new CourseCreatedResponse(course.Id, course.Slug));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> UpdateCourse(Guid id, UpdateCourseRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");

        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .Include(c => c.LearningObjectives)
            .Include(c => c.Prerequisites)
            .Include(c => c.CompletionSettings)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();

        if (!isAdmin && (course.IsEditLocked || course.Status is CourseStatus.Published or CourseStatus.Archived))
            return Conflict(new ProblemDetails { Status = 409, Title = "Courses can only be edited while in draft or revision status." });

        if (request.Title != null) course.Title = request.Title.Trim();
        if (request.Slug != null)
        {
            if (await dbContext.Courses.AnyAsync(c => c.Slug == request.Slug && c.Id != id, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "A course with this slug already exists" });
            course.Slug = request.Slug.Trim().ToLowerInvariant();
        }
        if (request.ShortDescription != null) course.ShortDescription = request.ShortDescription.Trim();
        if (request.FullDescription != null) course.FullDescription = request.FullDescription.Trim();
        if (request.TargetAudience != null) course.TargetAudience = string.IsNullOrWhiteSpace(request.TargetAudience) ? null : request.TargetAudience.Trim();
        if (request.ThumbnailUrl != null) course.ThumbnailUrl = request.ThumbnailUrl;
        if (request.BannerUrl != null) course.BannerUrl = request.BannerUrl;
        if (request.PromotionalVideoUrl != null) course.PromotionalVideoUrl = request.PromotionalVideoUrl;
        if (request.DepartmentId.HasValue) course.DepartmentId = request.DepartmentId.Value;
        if (request.CategoryId.HasValue) course.CategoryId = request.CategoryId.Value;
        if (request.SubcategoryId.HasValue) course.SubcategoryId = request.SubcategoryId.Value;
        if (request.AcademicProgramId.HasValue) course.AcademicProgramId = request.AcademicProgramId.Value;
        if (request.CourseTypeId.HasValue) course.CourseTypeEntityId = request.CourseTypeId.Value;
        if (request.Ownership.HasValue) course.Ownership = request.Ownership.Value;
        if (request.Difficulty.HasValue) course.Difficulty = request.Difficulty.Value;
        if (request.Language != null) course.Language = string.IsNullOrWhiteSpace(request.Language) ? "en" : request.Language.Trim();
        if (request.DurationMinutes.HasValue) course.DurationMinutes = request.DurationMinutes.Value;
        if (request.Price.HasValue) course.Price = request.Price.Value;
        if (request.DiscountPrice.HasValue) course.DiscountPrice = request.DiscountPrice.Value;
        if (request.CertificateAvailable.HasValue) course.CertificateAvailable = request.CertificateAvailable.Value;
        if (request.Visibility.HasValue) course.Visibility = request.Visibility.Value;
        if (request.EnrollmentStartUtc.HasValue) course.EnrollmentStartUtc = request.EnrollmentStartUtc.Value;
        if (request.EnrollmentEndUtc.HasValue) course.EnrollmentEndUtc = request.EnrollmentEndUtc.Value;
        if (request.CourseStartUtc.HasValue) course.CourseStartUtc = request.CourseStartUtc.Value;
        if (request.CourseEndUtc.HasValue) course.CourseEndUtc = request.CourseEndUtc.Value;

        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        if (request.LearningObjectives != null)
        {
            dbContext.CourseLearningObjectives.RemoveRange(course.LearningObjectives);
            var objectives = request.LearningObjectives
                .Where(o => !string.IsNullOrWhiteSpace(o))
                .Select((o, i) => new CourseLearningObjective
                {
                    Id = Guid.NewGuid(),
                    CourseId = course.Id,
                    Description = o.Trim(),
                    Position = i
                }).ToList();
            dbContext.CourseLearningObjectives.AddRange(objectives);
        }

        if (request.Prerequisites != null)
        {
            dbContext.CoursePrerequisites.RemoveRange(course.Prerequisites);
            var prerequisites = request.Prerequisites
                .Where(p => p.Type != PrerequisiteType.Course || p.RequiredCourseId.HasValue)
                .Select(p => new CoursePrerequisite
                {
                    Id = Guid.NewGuid(),
                    CourseId = course.Id,
                    Type = p.Type,
                    RequiredCourseId = p.RequiredCourseId,
                    RequiredCertification = p.RequiredCertification,
                    RequiredKnowledge = p.RequiredKnowledge,
                    IsMandatory = p.IsMandatory
                }).ToList();
            dbContext.CoursePrerequisites.AddRange(prerequisites);
        }

        if (request.CompletionSettings != null)
        {
            if (course.CompletionSettings == null)
            {
                dbContext.CourseCompletionSettings.Add(new CourseCompletionSettings
                {
                    Id = Guid.NewGuid(),
                    CourseId = course.Id,
                    RequireAllLessons = request.CompletionSettings.RequireAllLessons,
                    RequireAllAssessments = request.CompletionSettings.RequireAllAssessments,
                    PassingScorePercent = request.CompletionSettings.PassingScorePercent,
                    RequireAttendance = request.CompletionSettings.RequireAttendance,
                    MinimumAttendancePercent = request.CompletionSettings.MinimumAttendancePercent,
                    CertificateEligible = request.CompletionSettings.CertificateEligible,
                    CertificateTemplateId = request.CompletionSettings.CertificateTemplateId,
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                });
            }
            else
            {
                course.CompletionSettings.RequireAllLessons = request.CompletionSettings.RequireAllLessons;
                course.CompletionSettings.RequireAllAssessments = request.CompletionSettings.RequireAllAssessments;
                course.CompletionSettings.PassingScorePercent = request.CompletionSettings.PassingScorePercent;
                course.CompletionSettings.RequireAttendance = request.CompletionSettings.RequireAttendance;
                course.CompletionSettings.MinimumAttendancePercent = request.CompletionSettings.MinimumAttendancePercent;
                course.CompletionSettings.CertificateEligible = request.CompletionSettings.CertificateEligible;
                course.CompletionSettings.CertificateTemplateId = request.CompletionSettings.CertificateTemplateId;
                course.CompletionSettings.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/departments", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/categories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        return Ok(new CourseUpdatedResponse(id, course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/submit-for-review")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> SubmitForReview(Guid id, SubmitForReviewRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses
            .Include(c => c.Sections).ThenInclude(s => s.Lessons)
            .Include(c => c.LearningObjectives)
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (course.InstructorUserId != userId)
        {
            var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
            if (!isAdmin && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
                return Forbid();
        }

        if (course.Status != CourseStatus.Draft && course.Status != CourseStatus.Rejected)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only draft or rejected courses can be submitted for review" });

        var validationErrors = ValidateCourseForReview(course);
        if (validationErrors.Count > 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Course is not ready for review", Detail = string.Join("; ", validationErrors) });

        var oldStatus = course.Status;
        course.Status = CourseStatus.PendingReview;
        course.IsEditLocked = true;
        course.EditLockedAtUtc = DateTimeOffset.UtcNow;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var versionNumber = await dbContext.CourseSubmissions
            .Where(submission => submission.CourseId == id)
            .MaxAsync(submission => (int?)submission.VersionNumber, cancellationToken) ?? 0;
        dbContext.CourseSubmissions.Add(new CourseSubmission
        {
            Id = Guid.NewGuid(),
            CourseId = id,
            VersionNumber = versionNumber + 1,
            SubmittedByInstructorId = userId,
            Status = CourseSubmissionStatus.Submitted,
            RevisionSummary = request.Reason,
            SubmittedAtUtc = DateTimeOffset.UtcNow
        });

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = oldStatus,
            ToStatus = CourseStatus.PendingReview,
            Reason = request.Reason ?? "Submitted for review",
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> ApproveCourse(Guid id, ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (course.Status != CourseStatus.PendingReview && course.Status != CourseStatus.Approved)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only pending review courses can be approved" });

        var oldStatus = course.Status;
        course.Status = CourseStatus.Approved;
        course.IsEditLocked = true;
        course.EditLockedAtUtc = DateTimeOffset.UtcNow;
        course.ReviewedByUserId = userId;
        course.ReviewedAtUtc = DateTimeOffset.UtcNow;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var latestSubmission = await dbContext.CourseSubmissions
            .Where(submission => submission.CourseId == id)
            .OrderByDescending(submission => submission.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestSubmission != null)
        {
            latestSubmission.Status = CourseSubmissionStatus.Approved;
            latestSubmission.ReviewerId = userId;
            latestSubmission.ReviewDecision = "Approved";
            latestSubmission.ReviewerComments = request.Reason;
            latestSubmission.ReviewedAtUtc = DateTimeOffset.UtcNow;
        }

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = oldStatus,
            ToStatus = CourseStatus.Approved,
            Reason = request.Reason,
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> RejectCourse(Guid id, ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (course.Status != CourseStatus.PendingReview && course.Status != CourseStatus.Approved)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only pending review courses can be rejected" });

        var oldStatus = course.Status;
        course.Status = CourseStatus.Rejected;
        course.IsEditLocked = false;
        course.EditLockedAtUtc = null;
        course.EditLockedByUserId = null;
        course.EditLockReason = null;
        course.ReviewedByUserId = userId;
        course.ReviewedAtUtc = DateTimeOffset.UtcNow;
        course.RejectionReason = request.Reason;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var latestSubmission = await dbContext.CourseSubmissions
            .Where(submission => submission.CourseId == id)
            .OrderByDescending(submission => submission.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestSubmission != null)
        {
            latestSubmission.Status = CourseSubmissionStatus.RevisionRequested;
            latestSubmission.ReviewerId = userId;
            latestSubmission.ReviewDecision = "Revision Requested";
            latestSubmission.ReviewerComments = request.Reason;
            latestSubmission.ReviewedAtUtc = DateTimeOffset.UtcNow;
        }

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = oldStatus,
            ToStatus = CourseStatus.Rejected,
            Reason = request.Reason,
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/lock-editing")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> LockEditing(Guid id, LockEditingRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        course.IsEditLocked = true;
        course.EditLockedByUserId = userId;
        course.EditLockedAtUtc = DateTimeOffset.UtcNow;
        course.EditLockReason = request.Reason;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/unlock-editing")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> UnlockEditing(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out _)) return Unauthorized();

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        course.IsEditLocked = false;
        course.EditLockedByUserId = null;
        course.EditLockedAtUtc = null;
        course.EditLockReason = null;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/request-edit-access")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> RequestEditAccess(Guid id, EditAccessRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.Include(c => c.Instructors).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId && !course.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        if (!course.IsEditLocked)
            return Conflict(new ProblemDetails { Status = 409, Title = "Course editing is not locked." });

        var pending = await dbContext.CourseEditLockRequests
            .FirstOrDefaultAsync(r => r.CourseId == id && r.Status == "Pending", cancellationToken);
        if (pending is not null)
            return Conflict(new ProblemDetails { Status = 409, Title = "An edit access request is already pending." });

        var req = new CourseEditLockRequest
        {
            Id = Guid.NewGuid(),
            CourseId = id,
            RequestedByUserId = userId,
            Status = "Pending",
            Reason = request.Reason,
            RequestedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.CourseEditLockRequests.Add(req);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new EditAccessRequestResponse(req.Id, req.Status, req.RequestedAtUtc));
    }

    [HttpGet("edit-lock-requests")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> GetEditLockRequests([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var query = dbContext.CourseEditLockRequests.AsNoTracking()
            .Include(r => r.Course)
            .Include(r => r.RequestedBy)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(r => r.Status == status);
        var items = await query.OrderByDescending(r => r.RequestedAtUtc)
            .Select(r => new EditLockRequestResponse(
                r.Id, r.CourseId, r.Course.Title, r.RequestedByUserId,
                r.RequestedBy.FirstName + " " + r.RequestedBy.LastName,
                r.Status, r.Reason, r.RequestedAtUtc, r.ReviewedAtUtc, r.ReviewComment))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("edit-lock-requests/{requestId:guid}/approve")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> ApproveEditLockRequest(Guid requestId, ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var req = await dbContext.CourseEditLockRequests.Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);
        if (req is null) return NotFound(new ProblemDetails { Status = 404, Title = "Request not found" });
        if (req.Status != "Pending")
            return Conflict(new ProblemDetails { Status = 409, Title = "Only pending requests can be approved." });

        var course = req.Course;
        req.Status = "Approved";
        req.ReviewedByUserId = userId;
        req.ReviewedAtUtc = DateTimeOffset.UtcNow;
        req.ReviewComment = request.Reason;

        course.IsEditLocked = false;
        course.EditLockedByUserId = null;
        course.EditLockedAtUtc = null;
        course.EditLockReason = null;
        if (course.Status is CourseStatus.PendingReview or CourseStatus.Approved)
            course.Status = CourseStatus.Rejected;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new EditAccessRequestResponse(req.Id, req.Status, req.RequestedAtUtc));
    }

    [HttpPost("edit-lock-requests/{requestId:guid}/reject")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> RejectEditLockRequest(Guid requestId, ReviewDecisionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var req = await dbContext.CourseEditLockRequests.FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);
        if (req is null) return NotFound(new ProblemDetails { Status = 404, Title = "Request not found" });
        if (req.Status != "Pending")
            return Conflict(new ProblemDetails { Status = 409, Title = "Only pending requests can be rejected." });

        req.Status = "Rejected";
        req.ReviewedByUserId = userId;
        req.ReviewedAtUtc = DateTimeOffset.UtcNow;
        req.ReviewComment = request.Reason;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new EditAccessRequestResponse(req.Id, req.Status, req.RequestedAtUtc));
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> PublishCourse(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (course.Status != CourseStatus.Approved)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only approved courses can be published" });

        var oldStatus = course.Status;
        course.Status = CourseStatus.Published;
        course.IsEditLocked = true;
        course.PublishedAtUtc = DateTimeOffset.UtcNow;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = oldStatus,
            ToStatus = CourseStatus.Published,
            Reason = "Course published",
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/departments", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/categories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/archive")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> ArchiveCourse(Guid id, ArchiveCourseRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var course = await dbContext.Courses.Include(item => item.Instructors)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();

        if (course.Status == CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = 409, Title = "Course is already archived" });

        var oldStatus = course.Status;
        course.Status = CourseStatus.Archived;
        course.IsEditLocked = true;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = oldStatus,
            ToStatus = CourseStatus.Archived,
            Reason = request.Reason,
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/departments", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/categories", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/subcategories", cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/retire")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> RetireCourse(Guid id, RetireCourseRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (course.Status == CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = 409, Title = "Course is already archived" });

        var oldStatus = course.Status;
        course.Status = CourseStatus.Archived;
        course.IsEditLocked = true;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            FromStatus = oldStatus,
            ToStatus = CourseStatus.Archived,
            Reason = request.Reason ?? "Course retired",
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("bulk-action")]
    [Authorize(Roles = "SuperAdministrator")]
    public async Task<IActionResult> BulkAction(BulkActionRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        if (request.CourseIds is null || request.CourseIds.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "No courses selected" });

        var courses = await dbContext.Courses
            .Where(c => request.CourseIds.Contains(c.Id))
            .ToListAsync(cancellationToken);

        if (courses.Count != request.CourseIds.Count)
            return NotFound(new ProblemDetails { Status = 404, Title = "One or more courses not found" });

        var results = new List<BulkActionResult>();

        foreach (var course in courses)
        {
            try
            {
                var oldStatus = course.Status;
                bool success = true;
                string? error = null;

                switch (request.Action.ToLowerInvariant())
                {
                    case "archive":
                        if (course.Status == CourseStatus.Archived)
                        {
                            success = false;
                            error = "Already archived";
                        }
                        else
                        {
                            course.Status = CourseStatus.Archived;
                        }
                        break;
                    case "unpublish":
                        if (course.Status != CourseStatus.Published)
                        {
                            success = false;
                            error = "Only published courses can be unpublished";
                        }
                        else
                        {
                            course.Status = CourseStatus.Unpublished;
                            course.UnpublishedAtUtc = DateTimeOffset.UtcNow;
                        }
                        break;
                    case "retire":
                        if (course.Status == CourseStatus.Archived)
                        {
                            success = false;
                            error = "Already archived";
                        }
                        else
                        {
                            course.Status = CourseStatus.Archived;
                        }
                        break;
                    case "feature":
                        course.IsFeatured = true;
                        break;
                    case "unfeature":
                        course.IsFeatured = false;
                        break;
                    default:
                        success = false;
                        error = $"Unknown action: {request.Action}";
                        break;
                }

                if (success)
                {
                    course.UpdatedAtUtc = DateTimeOffset.UtcNow;
                    dbContext.CourseStatusHistory.Add(new CourseStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        CourseId = course.Id,
                        FromStatus = oldStatus,
                        ToStatus = course.Status,
                        Reason = request.Reason ?? $"Bulk {request.Action}",
                        ChangedByUserId = userId,
                        ChangedAtUtc = DateTimeOffset.UtcNow
                    });
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                results.Add(new BulkActionResult(course.Id, course.Title, success, error));
            }
            catch (Exception ex)
            {
                results.Add(new BulkActionResult(course.Id, course.Title, false, ex.Message));
            }
        }

        return Ok(new BulkActionResponse(results));
    }

    [HttpPost("{id:guid}/duplicate")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> DuplicateCourse(Guid id, DuplicateCourseRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");

        var sourceCourse = await dbContext.Courses.AsNoTracking()
            .Include(c => c.LearningObjectives)
            .Include(c => c.Prerequisites)
            .Include(c => c.CompletionSettings)
            .Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (sourceCourse is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        if (!isAdmin && sourceCourse.InstructorUserId != userId && !sourceCourse.Instructors.Any(ci => ci.InstructorUserId == userId && ci.IsCourseOwner))
            return Forbid();

        var newSlug = (request.NewSlug ?? $"{sourceCourse.Slug}-copy-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}").Trim().ToLowerInvariant();
        if (await dbContext.Courses.AnyAsync(course => course.Slug.ToLower() == newSlug, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A course with this slug already exists" });

        var newCourse = new Course
        {
            Id = Guid.NewGuid(),
            Title = request.NewTitle ?? $"{sourceCourse.Title} (Copy)",
            Slug = newSlug,
            ShortDescription = sourceCourse.ShortDescription,
            FullDescription = sourceCourse.FullDescription,
            ThumbnailUrl = sourceCourse.ThumbnailUrl,
            PromotionalVideoUrl = sourceCourse.PromotionalVideoUrl,
            DepartmentId = sourceCourse.DepartmentId,
            CategoryId = sourceCourse.CategoryId,
            SubcategoryId = sourceCourse.SubcategoryId,
            AcademicProgramId = sourceCourse.AcademicProgramId,
            CourseTypeEntityId = sourceCourse.CourseTypeEntityId,
            InstructorUserId = userId,
            Ownership = sourceCourse.Ownership,
            Difficulty = sourceCourse.Difficulty,
            Language = sourceCourse.Language,
            DurationMinutes = sourceCourse.DurationMinutes,
            Price = sourceCourse.Price,
            DiscountPrice = sourceCourse.DiscountPrice,
            CertificateAvailable = sourceCourse.CertificateAvailable,
            Status = CourseStatus.Draft,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Courses.Add(newCourse);

        if (sourceCourse.LearningObjectives?.Count > 0)
        {
            var objectives = sourceCourse.LearningObjectives
                .Select(o => new CourseLearningObjective
                {
                    Id = Guid.NewGuid(),
                    CourseId = newCourse.Id,
                    Description = o.Description,
                    Position = o.Position
                }).ToList();
            dbContext.CourseLearningObjectives.AddRange(objectives);
        }

        if (sourceCourse.Prerequisites?.Count > 0)
        {
            var prerequisites = sourceCourse.Prerequisites
                .Select(p => new CoursePrerequisite
                {
                    Id = Guid.NewGuid(),
                    CourseId = newCourse.Id,
                    Type = p.Type,
                    RequiredCourseId = p.RequiredCourseId,
                    RequiredCertification = p.RequiredCertification,
                    RequiredKnowledge = p.RequiredKnowledge,
                    IsMandatory = p.IsMandatory
                }).ToList();
            dbContext.CoursePrerequisites.AddRange(prerequisites);
        }

        if (sourceCourse.CompletionSettings != null)
        {
            dbContext.CourseCompletionSettings.Add(new CourseCompletionSettings
            {
                Id = Guid.NewGuid(),
                CourseId = newCourse.Id,
                RequireAllLessons = sourceCourse.CompletionSettings.RequireAllLessons,
                RequireAllAssessments = sourceCourse.CompletionSettings.RequireAllAssessments,
                PassingScorePercent = sourceCourse.CompletionSettings.PassingScorePercent,
                RequireAttendance = sourceCourse.CompletionSettings.RequireAttendance,
                MinimumAttendancePercent = sourceCourse.CompletionSettings.MinimumAttendancePercent,
                CertificateEligible = sourceCourse.CompletionSettings.CertificateEligible,
                CertificateTemplateId = sourceCourse.CompletionSettings.CertificateTemplateId,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        dbContext.CourseInstructors.Add(new CourseInstructor
        {
            Id = Guid.NewGuid(),
            CourseId = newCourse.Id,
            InstructorUserId = userId,
            Role = InstructorRole.Primary,
            IsCourseOwner = true,
            AssignedAtUtc = DateTimeOffset.UtcNow
        });

        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(),
            CourseId = newCourse.Id,
            FromStatus = CourseStatus.Draft,
            ToStatus = CourseStatus.Draft,
            Reason = $"Duplicated from course {sourceCourse.Id}",
            ChangedByUserId = userId,
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetCourse), new { id = newCourse.Id }, new CourseCreatedResponse(newCourse.Id, newCourse.Slug));
    }

    [HttpPost("{id:guid}/thumbnail")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadThumbnail(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "A course cover image is required." });
        if (file.Length > 10 * 1024 * 1024)
            return BadRequest(new ProblemDetails { Status = 400, Title = "The course cover image exceeds 10 MB." });

        var course = await dbContext.Courses.Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();
        if (!isAdmin && (course.IsEditLocked || course.Status is CourseStatus.Published or CourseStatus.Archived))
            return Conflict(new ProblemDetails { Status = 409, Title = "The course cover can only be changed in draft or revision status." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };
        if (!allowed.TryGetValue(extension, out var expectedMime) ||
            !string.Equals(file.ContentType, expectedMime, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Only JPEG, PNG and WebP course cover images are allowed." });

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        var header = new byte[12];
        var headerLength = await buffer.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        var validSignature =
            (headerLength >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) ||
            (headerLength >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) ||
            (headerLength >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 &&
             header[3] == 0x46 && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50);
        if (!validSignature)
            return BadRequest(new ProblemDetails { Status = 400, Title = "The uploaded file content is not a valid image." });

        var storageKey = $"public/course-covers/{course.Id:N}/{Guid.NewGuid():N}{extension}";
        buffer.Position = 0;
        var upload = await storageProvider.UploadAsync(buffer, storageKey, expectedMime, file.FileName, cancellationToken);
        course.ThumbnailUrl = upload.PublicUrl;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/courses", cancellationToken);
        return Ok(new { thumbnailUrl = upload.PublicUrl });
    }

    [HttpPost("{id:guid}/promotional-video")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    [RequestSizeLimit(500 * 1024 * 1024)]
    public async Task<IActionResult> UploadPromotionalVideo(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "A promotional video file is required." });
        if (file.Length > 500 * 1024 * 1024)
            return BadRequest(new ProblemDetails { Status = 400, Title = "The promotional video exceeds 500 MB." });

        var course = await dbContext.Courses.Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();
        if (!isAdmin && (course.IsEditLocked || course.Status is CourseStatus.Published or CourseStatus.Archived))
            return Conflict(new ProblemDetails { Status = 409, Title = "The promotional video can only be changed in draft or revision status." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".mp4"] = "video/mp4",
            [".webm"] = "video/webm",
            [".mov"] = "video/quicktime",
            [".mkv"] = "video/x-matroska"
        };
        if (!allowed.TryGetValue(extension, out var expectedMime) ||
            !string.Equals(file.ContentType, expectedMime, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Only MP4, WebM, MOV and MKV video files are allowed." });

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        var storageKey = $"public/course-videos/{course.Id:N}/{Guid.NewGuid():N}{extension}";
        buffer.Position = 0;
        var upload = await storageProvider.UploadAsync(buffer, storageKey, expectedMime, file.FileName, cancellationToken);
        course.PromotionalVideoUrl = upload.PublicUrl;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/courses", cancellationToken);
        return Ok(new { promotionalVideoUrl = upload.PublicUrl });
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> DeleteCourse(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var course = await dbContext.Courses.Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found" });

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();
        var isAdmin = await userManager.IsInRoleAsync(user, "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();
        if (course.Status != CourseStatus.Draft)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only draft courses can be deleted." });
        if (await dbContext.CourseSubmissions.AnyAsync(submission => submission.CourseId == id, cancellationToken) ||
            await dbContext.Enrollments.AnyAsync(enrollment => enrollment.CourseId == id, cancellationToken) ||
            await dbContext.CourseCertificates.AnyAsync(certificate => certificate.Enrollment.CourseId == id, cancellationToken) ||
            await dbContext.PaymentOrderItems.AnyAsync(item => item.CourseId == id, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "This course has protected academic or financial records and cannot be deleted." });

        var assignments = await dbContext.InstructorCourseAssignments
            .Where(assignment => assignment.CourseId == id)
            .ToListAsync(cancellationToken);
        if (assignments.Count > 0)
        {
            dbContext.InstructorCourseAssignments.RemoveRange(assignments);
        }
        dbContext.Courses.Remove(course);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static IQueryable<Course> ApplySorting(IQueryable<Course> query, string? sortBy, string? sortDir)
    {
        var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("title", false) => query.OrderBy(c => c.Title),
            ("title", true) => query.OrderByDescending(c => c.Title),
            ("createdatutc", false) => query.OrderBy(c => c.CreatedAtUtc),
            ("createdatutc", true) => query.OrderByDescending(c => c.CreatedAtUtc),
            ("updatedatutc", false) => query.OrderBy(c => c.UpdatedAtUtc),
            ("updatedatutc", true) => query.OrderByDescending(c => c.UpdatedAtUtc),
            ("status", false) => query.OrderBy(c => c.Status),
            ("status", true) => query.OrderByDescending(c => c.Status),
            ("price", false) => query.OrderBy(c => c.Price),
            ("price", true) => query.OrderByDescending(c => c.Price),
            _ => query.OrderByDescending(c => c.CreatedAtUtc)
        };
    }

    private static List<string> ValidateCourseForReview(Course course)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(course.Title)) errors.Add("Title is required");
        if (string.IsNullOrWhiteSpace(course.Slug)) errors.Add("Slug is required");
        if (string.IsNullOrWhiteSpace(course.ShortDescription)) errors.Add("Short description is required");
        if (string.IsNullOrWhiteSpace(course.FullDescription)) errors.Add("Full description is required");
        if (course.DepartmentId == Guid.Empty) errors.Add("Department is required");
        if (course.CategoryId == Guid.Empty) errors.Add("Category is required");
        if (course.DurationMinutes <= 0) errors.Add("Duration must be greater than zero");
        if (course.LearningObjectives.Count == 0) errors.Add("Add at least one learning outcome");
        if (course.Sections.Count == 0 || !course.Sections.Any(section => section.Lessons.Count > 0))
            errors.Add("Add at least one section containing a lesson");
        if (course.Price < 0) errors.Add("Price cannot be negative");
        if (course.DiscountPrice.HasValue && course.DiscountPrice.Value < 0) errors.Add("Discount price cannot be negative");
        if (course.DiscountPrice.HasValue && course.DiscountPrice.Value > course.Price) errors.Add("Discount price cannot exceed the course price");
        if (course.EnrollmentStartUtc.HasValue && course.EnrollmentEndUtc.HasValue &&
            course.EnrollmentEndUtc.Value < course.EnrollmentStartUtc.Value)
            errors.Add("Enrollment end date cannot be before the enrollment start date");
        if (course.CourseStartUtc.HasValue && course.CourseEndUtc.HasValue &&
            course.CourseEndUtc.Value < course.CourseStartUtc.Value)
            errors.Add("Course end date cannot be before the course start date");
        if (string.IsNullOrWhiteSpace(course.Language)) errors.Add("Primary course language is required");
        return errors;
    }

    private static CourseDetailResponse ToDetailResponse(Course course) => new(
        course.Id, course.Title, course.Slug, course.ShortDescription, course.FullDescription,
        course.TargetAudience,
        course.ThumbnailUrl, course.BannerUrl, course.PromotionalVideoUrl,
        course.DepartmentId, course.Department.Name, course.Department.Slug,
        course.CategoryId, course.Category.Name, course.Category.Slug,
        course.SubcategoryId, course.Subcategory?.Name, course.Subcategory?.Slug,
        course.AcademicProgramId, course.AcademicProgram?.Name, course.AcademicProgram?.Slug,
        course.CourseTypeEntityId, course.CourseType?.Name, course.CourseType?.Slug,
        course.InstructorUserId, course.Instructor != null ? $"{course.Instructor.FirstName} {course.Instructor.LastName}" : null,
        course.Ownership, course.Difficulty.ToString(), course.Language, course.DurationMinutes,
        course.Price, course.DiscountPrice, course.CertificateAvailable, course.Status.ToString(),
        course.Visibility.ToString(),
        course.IsEditLocked,
        course.CreatedAtUtc, course.UpdatedAtUtc, course.PublishedAtUtc,
        course.UnpublishedAtUtc,
        course.ReviewedAtUtc, course.RejectionReason, course.ReviewerComments,
        course.EnrollmentStartUtc, course.EnrollmentEndUtc,
        course.CourseStartUtc, course.CourseEndUtc,
        course.Instructors.Select(ci => new InstructorSummary(ci.InstructorUserId, $"{ci.Instructor.FirstName} {ci.Instructor.LastName}", ci.Role.ToString(), ci.IsCourseOwner)).ToList(),
        course.LearningObjectives.Select(o => new LearningObjectiveResponse(o.Id, o.Description, o.Position)).ToList(),
        course.Sections.Select(s => new SectionSummary(s.Id, s.Title, s.Description, s.Position, s.Lessons.Count)).ToList(),
        course.Prerequisites.Select(p => new PrerequisiteResponse(p.Id, p.Type.ToString(), p.RequiredCourseId, p.RequiredCourse?.Title, p.RequiredCertification, p.RequiredKnowledge, p.IsMandatory)).ToList(),
        course.Reviews.Select(r => new ReviewResponse(r.Id, r.StudentUserId, $"{r.Student.FirstName} {r.Student.LastName}", r.Rating, r.Title, r.Comment, r.IsVerifiedPurchase, r.CreatedAtUtc)).ToList(),
        course.StatusHistory.Select(h => new StatusHistoryResponse(h.Id, h.FromStatus.ToString(), h.ToStatus.ToString(), h.Reason, h.ChangedByUserId, h.ChangedBy != null ? $"{h.ChangedBy.FirstName} {h.ChangedBy.LastName}" : null, h.ChangedAtUtc)).ToList(),
        course.CompletionSettings != null ? new CompletionSettingsResponse(
            course.CompletionSettings.RequireAllLessons,
            course.CompletionSettings.RequireAllAssessments,
            course.CompletionSettings.PassingScorePercent,
            course.CompletionSettings.RequireAttendance,
            course.CompletionSettings.MinimumAttendancePercent,
            course.CompletionSettings.CertificateEligible,
            course.CompletionSettings.CertificateTemplateId) : null,
        CalculateContentReadiness(course)
    );

    [HttpGet("{id:guid}/readiness")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> GetReadiness(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await dbContext.Courses
            .Include(c => c.Instructors)
            .Include(c => c.Sections).ThenInclude(s => s.Lessons)
            .Include(c => c.LearningObjectives)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();
        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();
        var missing = ValidateCourseForReview(course);
        var readiness = CalculateContentReadiness(course);
        return Ok(new CourseReadinessResponse(Math.Round(readiness, 1), missing.Count == 0, missing));
    }

    [HttpGet("{id:guid}/submissions")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> GetSubmissions(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await dbContext.Courses.Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();
        var isAdminOrReviewer = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdminOrReviewer && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId))
            return Forbid();
        var submissions = await dbContext.CourseSubmissions.AsNoTracking()
            .Include(submission => submission.ReviewComments)
            .Include(submission => submission.Reviewer)
            .Where(submission => submission.CourseId == id)
            .OrderByDescending(submission => submission.SubmittedAtUtc)
            .Select(submission => new CourseSubmissionResponse(
                submission.Id, submission.VersionNumber, submission.Status.ToString(),
                submission.RevisionSummary, submission.ReviewDecision, submission.ReviewerComments,
                submission.SubmittedAtUtc, submission.ReviewedAtUtc,
                submission.Reviewer != null ? submission.Reviewer.FirstName + " " + submission.Reviewer.LastName : null,
                submission.ReviewComments.Select(comment => new CourseReviewCommentResponse(
                    comment.Id, comment.CourseField, comment.Comment, comment.RequestedAction,
                    comment.CreatedAtUtc, comment.ResolvedAtUtc)).ToList()))
            .ToListAsync(cancellationToken);
        return Ok(submissions);
    }

    [HttpGet("{id:guid}/preview")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> Preview(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await dbContext.Courses
            .Include(c => c.Department).Include(c => c.Category).Include(c => c.Subcategory)
            .Include(c => c.AcademicProgram).Include(c => c.CourseType)
            .Include(c => c.Instructors).ThenInclude(instructor => instructor.Instructor)
            .Include(c => c.Sections).ThenInclude(section => section.Lessons)
            .Include(c => c.LearningObjectives)
            .Include(c => c.Prerequisites).ThenInclude(prerequisite => prerequisite.RequiredCourse)
            .Include(c => c.CompletionSettings)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();
        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId))
            return Forbid();
        return Ok(ToDetailResponse(course));
    }

    [HttpPost("{id:guid}/restore")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await dbContext.Courses.Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();
        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();
        if (course.Status != CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only archived courses can be restored" });
        var oldStatus = course.Status;
        course.Status = CourseStatus.Draft;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(), CourseId = course.Id, FromStatus = oldStatus, ToStatus = CourseStatus.Draft,
            Reason = "Course restored", ChangedByUserId = userId, ChangedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    [HttpPost("{id:guid}/unpublish")]
    [Authorize(Roles = "SuperAdministrator,Instructor")]
    public async Task<IActionResult> Unpublish(Guid id, UnpublishCourseRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var course = await dbContext.Courses.Include(c => c.Instructors)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (course is null) return NotFound();
        var isAdmin = await userManager.IsInRoleAsync(await userManager.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException(), "SuperAdministrator");
        if (!isAdmin && course.InstructorUserId != userId &&
            !course.Instructors.Any(instructor => instructor.InstructorUserId == userId && instructor.IsCourseOwner))
            return Forbid();
        if (course.Status != CourseStatus.Published)
            return Conflict(new ProblemDetails { Status = 409, Title = "Only published courses can be unpublished" });
        var oldStatus = course.Status;
        course.Status = CourseStatus.Unpublished;
        course.UnpublishedAtUtc = DateTimeOffset.UtcNow;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        dbContext.CourseStatusHistory.Add(new CourseStatusHistory
        {
            Id = Guid.NewGuid(), CourseId = course.Id, FromStatus = oldStatus, ToStatus = CourseStatus.Unpublished,
            Reason = request.Reason, ChangedByUserId = userId, ChangedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses", cancellationToken);
        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/catalog/courses", cancellationToken);
        return Ok(new StatusChangeResponse(course.Id, course.Status.ToString(), course.UpdatedAtUtc));
    }

    private static double CalculateContentReadiness(Course course)
    {
        var totalChecks = 0;
        var passedChecks = 0;

        // Course-level required fields
        totalChecks += 7; // Title, Slug, ShortDescription, FullDescription, Department, Category, Duration
        if (!string.IsNullOrWhiteSpace(course.Title)) passedChecks++;
        if (!string.IsNullOrWhiteSpace(course.Slug)) passedChecks++;
        if (!string.IsNullOrWhiteSpace(course.ShortDescription)) passedChecks++;
        if (!string.IsNullOrWhiteSpace(course.FullDescription)) passedChecks++;
        if (course.DepartmentId != Guid.Empty) passedChecks++;
        if (course.CategoryId != Guid.Empty) passedChecks++;
        if (course.DurationMinutes > 0) passedChecks++;

        // Sections and lessons
        if (course.Sections.Count > 0)
        {
            passedChecks++;
            totalChecks++;
        }
        else
        {
            totalChecks++;
        }

        totalChecks += course.Sections.Count * 2; // Each section: title + at least one lesson
        foreach (var section in course.Sections)
        {
            if (!string.IsNullOrWhiteSpace(section.Title)) passedChecks++;
            if (section.Lessons.Count > 0) passedChecks++;

            // Lesson-level checks
            foreach (var lesson in section.Lessons)
            {
                totalChecks += 2; // Title + content based on type
                if (!string.IsNullOrWhiteSpace(lesson.Title)) passedChecks++;

                var hasContent = lesson.LessonType switch
                {
                    LessonType.VideoLecture => !string.IsNullOrWhiteSpace(lesson.VideoUrl),
                    LessonType.TextLesson => !string.IsNullOrWhiteSpace(lesson.Content),
                    LessonType.PdfResource => !string.IsNullOrWhiteSpace(lesson.ResourceUrl),
                    LessonType.Presentation => !string.IsNullOrWhiteSpace(lesson.ResourceUrl) || !string.IsNullOrWhiteSpace(lesson.ExternalUrl),
                    LessonType.AudioLesson => !string.IsNullOrWhiteSpace(lesson.VideoUrl) || !string.IsNullOrWhiteSpace(lesson.ResourceUrl),
                    LessonType.ExternalLink => !string.IsNullOrWhiteSpace(lesson.ExternalUrl),
                    LessonType.Quiz => lesson.Assessment != null,
                    LessonType.Assignment => true, // Assignments are configured separately
                    LessonType.PracticalActivity => true,
                    _ => true
                };
                if (hasContent) passedChecks++;
            }
        }

        return totalChecks > 0 ? Math.Round((double)passedChecks / totalChecks * 100, 1) : 0;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record PagedResponse<T>(IReadOnlyCollection<T> Items, int Total, int Page, int PageSize);

    public sealed record CourseStatisticsResponse(
        int Total,
        int Published,
        int Draft,
        int PendingReview,
        int NeedsRevision,
        int Archived,
        int Approved,
        int AuthorizedTeachingAssignments);

    public sealed record CourseListItemResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl,
        string Department, string Category, string? Subcategory, string? AcademicProgram,
        string? CourseType, string Difficulty, string Language, int DurationMinutes,
        decimal Price, decimal? DiscountPrice, bool CertificateAvailable,
        string Status, bool IsEditLocked, string Ownership, string? InstructorName,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, DateTimeOffset? PublishedAtUtc,
        string? RejectionReason,
        IReadOnlyCollection<InstructorSummary> Instructors,
        int SectionCount, int LessonCount, int ObjectiveCount, int PrerequisiteCount, int ReviewCount,
        int StudentCount,
        string Visibility, DateTimeOffset? EnrollmentStartUtc, DateTimeOffset? EnrollmentEndUtc,
        double ContentReadinessPercent);

    public sealed record InstructorSummary(Guid UserId, string Name, string Role, bool IsCourseOwner);

    public sealed record CourseDetailResponse(
        Guid Id, string Title, string Slug, string ShortDescription, string FullDescription,
        string? TargetAudience,
        string? ThumbnailUrl, string? BannerUrl, string? PromotionalVideoUrl,
        Guid DepartmentId, string DepartmentName, string DepartmentSlug,
        Guid CategoryId, string CategoryName, string CategorySlug,
        Guid? SubcategoryId, string? SubcategoryName, string? SubcategorySlug,
        Guid? AcademicProgramId, string? AcademicProgramName, string? AcademicProgramSlug,
        Guid? CourseTypeId, string? CourseTypeName, string? CourseTypeSlug,
        Guid? InstructorUserId, string? InstructorName,
        CourseOwnership Ownership, string Difficulty, string Language, int DurationMinutes,
        decimal Price, decimal? DiscountPrice, bool CertificateAvailable, string Status,
        string Visibility,
        bool IsEditLocked,
        DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, DateTimeOffset? PublishedAtUtc,
        DateTimeOffset? UnpublishedAtUtc,
        DateTimeOffset? ReviewedAtUtc, string? RejectionReason, string? ReviewerComments,
        DateTimeOffset? EnrollmentStartUtc, DateTimeOffset? EnrollmentEndUtc,
        DateTimeOffset? CourseStartUtc, DateTimeOffset? CourseEndUtc,
        IReadOnlyCollection<InstructorSummary> Instructors,
        IReadOnlyCollection<LearningObjectiveResponse> LearningObjectives,
        IReadOnlyCollection<SectionSummary> Sections,
        IReadOnlyCollection<PrerequisiteResponse> Prerequisites,
        IReadOnlyCollection<ReviewResponse> Reviews,
        IReadOnlyCollection<StatusHistoryResponse> StatusHistory,
        CompletionSettingsResponse? CompletionSettings,
        double ContentReadinessPercent);

    public sealed record LearningObjectiveResponse(Guid Id, string Description, int Position);
    public sealed record SectionSummary(Guid Id, string Title, string Description, int Position, int LessonCount);
    public sealed record PrerequisiteResponse(Guid Id, string Type, Guid? RequiredCourseId, string? RequiredCourseTitle, string? RequiredCertification, string? RequiredKnowledge, bool IsMandatory);
    public sealed record ReviewResponse(Guid Id, Guid StudentUserId, string StudentName, int Rating, string? Title, string? Comment, bool IsVerifiedPurchase, DateTimeOffset CreatedAtUtc);
    public sealed record StatusHistoryResponse(Guid Id, string FromStatus, string ToStatus, string? Reason, Guid? ChangedByUserId, string? ChangedByName, DateTimeOffset ChangedAtUtc);
    public sealed record CompletionSettingsResponse(bool RequireAllLessons, bool RequireAllAssessments, int PassingScorePercent, bool RequireAttendance, int MinimumAttendancePercent, bool CertificateEligible, string? CertificateTemplateId);

    public sealed record CreateCourseRequest(
        [Required, StringLength(180)] string Title,
        [Required, StringLength(180)] string Slug,
        [Required, StringLength(500)] string ShortDescription,
        [Required, StringLength(10000)] string FullDescription,
        [StringLength(2000)] string? TargetAudience,
        Guid? DepartmentId,
        Guid? CategoryId,
        [StringLength(2048)] string? ThumbnailUrl,
        [StringLength(2048)] string? BannerUrl,
        [StringLength(2048)] string? PromotionalVideoUrl,
        Guid? SubcategoryId,
        Guid? AcademicProgramId,
        Guid? CourseTypeId,
        IReadOnlyCollection<string>? LearningObjectives,
        IReadOnlyCollection<PrerequisiteRequest>? Prerequisites,
        CompletionSettingsRequest? CompletionSettings,
        CourseOwnership Ownership = CourseOwnership.Individual,
        [Required] CourseDifficulty Difficulty = CourseDifficulty.Beginner,
        [StringLength(10)] string Language = "en",
        [Range(1, int.MaxValue)] int DurationMinutes = 0,
        [Range(0, double.MaxValue)] decimal Price = 0,
        [Range(0, double.MaxValue)] decimal? DiscountPrice = null,
        bool CertificateAvailable = true,
        CourseVisibility Visibility = CourseVisibility.Public,
        DateTimeOffset? EnrollmentStartUtc = null,
        DateTimeOffset? EnrollmentEndUtc = null,
        DateTimeOffset? CourseStartUtc = null,
        DateTimeOffset? CourseEndUtc = null);

    public sealed record UpdateCourseRequest(
        [StringLength(180)] string? Title,
        [StringLength(180)] string? Slug,
        [StringLength(500)] string? ShortDescription,
        [StringLength(10000)] string? FullDescription,
        [StringLength(2000)] string? TargetAudience,
        [StringLength(2048)] string? ThumbnailUrl,
        [StringLength(2048)] string? BannerUrl,
        [StringLength(2048)] string? PromotionalVideoUrl,
        Guid? DepartmentId,
        Guid? CategoryId,
        Guid? SubcategoryId,
        Guid? AcademicProgramId,
        Guid? CourseTypeId,
        CourseOwnership? Ownership,
        CourseDifficulty? Difficulty,
        [StringLength(10)] string? Language,
        int? DurationMinutes,
        decimal? Price,
        decimal? DiscountPrice,
        bool? CertificateAvailable,
        CourseVisibility? Visibility,
        DateTimeOffset? EnrollmentStartUtc,
        DateTimeOffset? EnrollmentEndUtc,
        DateTimeOffset? CourseStartUtc,
        DateTimeOffset? CourseEndUtc,
        IReadOnlyCollection<string>? LearningObjectives,
        IReadOnlyCollection<PrerequisiteRequest>? Prerequisites,
        CompletionSettingsRequest? CompletionSettings);

    public sealed record PrerequisiteRequest(
        [Required] PrerequisiteType Type,
        Guid? RequiredCourseId,
        [StringLength(200)] string? RequiredCertification,
        [StringLength(1000)] string? RequiredKnowledge,
        bool IsMandatory = true);

    public sealed record CompletionSettingsRequest(
        [StringLength(100)] string? CertificateTemplateId,
        bool RequireAllLessons = true,
        bool RequireAllAssessments = true,
        [Range(0, 100)] int PassingScorePercent = 70,
        bool RequireAttendance = false,
        [Range(0, 100)] int MinimumAttendancePercent = 80,
        bool CertificateEligible = true);

    public sealed record SubmitForReviewRequest([StringLength(1000)] string? Reason);
    public sealed record ReviewDecisionRequest([Required, StringLength(1000)] string Reason);
    public sealed record ArchiveCourseRequest([Required, StringLength(1000)] string Reason);
    public sealed record DuplicateCourseRequest([StringLength(180)] string? NewTitle, [StringLength(180)] string? NewSlug);

    public sealed record UnpublishCourseRequest([Required, StringLength(1000)] string Reason);
    public sealed record RetireCourseRequest([StringLength(1000)] string? Reason);

    public sealed record BulkActionRequest(
        [Required] List<Guid> CourseIds,
        [Required, StringLength(50)] string Action,
        [StringLength(1000)] string? Reason);

    public sealed record BulkActionResult(Guid CourseId, string Title, bool Success, string? Error);
    public sealed record BulkActionResponse(IReadOnlyCollection<BulkActionResult> Results);

    public sealed record CourseCreatedResponse(Guid Id, string Slug);
    public sealed record CourseUpdatedResponse(Guid Id, DateTimeOffset UpdatedAtUtc);
    public sealed record StatusChangeResponse(Guid Id, string Status, DateTimeOffset UpdatedAtUtc);
    public sealed record CourseReadinessResponse(double Percentage, bool IsReady, IReadOnlyCollection<string> MissingRequirements);
    public sealed record CourseSubmissionResponse(
        Guid Id,
        int VersionNumber,
        string Status,
        string? RevisionSummary,
        string? ReviewDecision,
        string? ReviewerComments,
        DateTimeOffset SubmittedAtUtc,
        DateTimeOffset? ReviewedAtUtc,
        string? ReviewerName,
        IReadOnlyCollection<CourseReviewCommentResponse> ReviewComments);
    public sealed record CourseReviewCommentResponse(
        Guid Id,
        string? CourseField,
        string Comment,
        string RequestedAction,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? ResolvedAtUtc);

    public sealed record LockEditingRequest(string? Reason);

    public sealed record EditAccessRequest(string? Reason);

    public sealed record EditAccessRequestResponse(Guid Id, string Status, DateTimeOffset RequestedAtUtc);

    public sealed record EditLockRequestResponse(Guid Id, Guid CourseId, string CourseTitle, Guid RequestedByUserId, string RequestedByName, string Status, string? Reason, DateTimeOffset RequestedAtUtc, DateTimeOffset? ReviewedAtUtc, string? ReviewComment);
}