using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorCourseService(ApplicationDbContext dbContext)
{
    public async Task<Course> CreateCourseAsync(Guid instructorProfileId, InstructorCourseInput input, CancellationToken cancellationToken)
    {
        var slug = await GenerateUniqueSlug(input.Title, cancellationToken);
        var assignedByUserId = await dbContext.InstructorProfiles.AsNoTracking()
            .Where(profile => profile.Id == instructorProfileId)
            .Select(profile => profile.UserId)
            .FirstOrDefaultAsync(cancellationToken);
        var course = new Course
        {
            Id = Guid.NewGuid(),
            Title = input.Title.Trim(),
            Slug = slug,
            ShortDescription = input.ShortDescription?.Trim() ?? string.Empty,
            FullDescription = input.FullDescription?.Trim() ?? string.Empty,
            ThumbnailUrl = input.ThumbnailUrl?.Trim(),
            PromotionalVideoUrl = input.PromotionalVideoUrl?.Trim(),
            Keywords = input.Keywords?.Trim() ?? string.Empty,
            Language = input.Language ?? "en",
            Price = input.Price ?? 0m,
            DiscountPrice = input.DiscountPrice,
            DurationMinutes = input.DurationMinutes ?? 0,
            Difficulty = input.Difficulty ?? CourseDifficulty.Beginner,
            Status = CourseStatus.Draft,
            DepartmentId = input.DepartmentId,
            CategoryId = input.CategoryId,
            SubcategoryId = input.SubcategoryId,
            AcademicProgramId = input.AcademicProgramId,
            CourseTypeEntityId = input.CourseTypeId,
            InstructorUserId = assignedByUserId,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Courses.Add(course);

        var assignment = new InstructorCourseAssignment
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = instructorProfileId,
            CourseId = course.Id,
            Role = "Primary",
            CanManageContent = true,
            CanManageStudents = true,
            CanGrade = true,
            CanViewAnalytics = true,
            AssignedAtUtc = DateTimeOffset.UtcNow,
            AssignedByUserId = assignedByUserId
        };
        dbContext.InstructorCourseAssignments.Add(assignment);
        if (assignedByUserId.HasValue)
        {
            dbContext.CourseInstructors.Add(new CourseInstructor
            {
                Id = Guid.NewGuid(),
                CourseId = course.Id,
                InstructorUserId = assignedByUserId.Value,
                Role = InstructorRole.Primary,
                IsCourseOwner = true,
                AssignedAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return course;
    }

    public async Task<Course> UpdateCourseAsync(Guid instructorProfileId, Guid courseId, InstructorCourseInput input, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageContent(instructorProfileId, courseId, cancellationToken);

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken)
            ?? throw new InvalidOperationException("Course not found.");

        course.Title = input.Title.Trim();
        course.ShortDescription = input.ShortDescription?.Trim() ?? string.Empty;
        course.FullDescription = input.FullDescription?.Trim() ?? string.Empty;
        course.ThumbnailUrl = input.ThumbnailUrl?.Trim();
        course.PromotionalVideoUrl = input.PromotionalVideoUrl?.Trim();
        course.Keywords = input.Keywords?.Trim() ?? string.Empty;
        course.Language = input.Language ?? "en";
        course.Price = input.Price ?? 0m;
        course.DiscountPrice = input.DiscountPrice;
        course.DurationMinutes = input.DurationMinutes ?? 0;
        course.Difficulty = input.Difficulty ?? CourseDifficulty.Beginner;
        course.DepartmentId = input.DepartmentId;
        course.CategoryId = input.CategoryId;
        course.SubcategoryId = input.SubcategoryId;
        course.AcademicProgramId = input.AcademicProgramId;
        course.CourseTypeEntityId = input.CourseTypeId;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return course;
    }

    public async Task SubmitForApprovalAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageContent(instructorProfileId, courseId, cancellationToken);

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken)
            ?? throw new InvalidOperationException("Course not found.");

        if (course.Status != CourseStatus.Draft)
            throw new InvalidOperationException("Only draft courses can be submitted for approval.");

        course.Status = CourseStatus.PendingReview;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<CourseSection> CreateSectionAsync(Guid instructorProfileId, Guid courseId, InstructorSectionInput input, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageContent(instructorProfileId, courseId, cancellationToken);

        var position = await dbContext.CourseSections
            .Where(s => s.CourseId == courseId)
            .MaxAsync(s => (int?)s.Position, cancellationToken) ?? 0;

        var section = new CourseSection
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            Title = input.Title.Trim(),
            Description = input.Description?.Trim() ?? string.Empty,
            LearningObjectivesJson = input.LearningObjectivesJson,
            CompletionRequirementsJson = input.CompletionRequirementsJson,
            Position = position + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseSections.Add(section);
        await dbContext.SaveChangesAsync(cancellationToken);
        return section;
    }

    public async Task<CourseSection> UpdateSectionAsync(Guid instructorProfileId, Guid sectionId, InstructorSectionInput input, CancellationToken cancellationToken)
    {
        var section = await dbContext.CourseSections
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken)
            ?? throw new InvalidOperationException("Section not found.");

        await VerifyInstructorCanManageContent(instructorProfileId, section.CourseId, cancellationToken);

        section.Title = input.Title.Trim();
        section.Description = input.Description?.Trim() ?? string.Empty;
        section.LearningObjectivesJson = input.LearningObjectivesJson;
        section.CompletionRequirementsJson = input.CompletionRequirementsJson;
        section.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return section;
    }

    public async Task<CourseLesson> CreateLessonAsync(Guid instructorProfileId, Guid sectionId, InstructorLessonInput input, CancellationToken cancellationToken)
    {
        var section = await dbContext.CourseSections
            .Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == sectionId, cancellationToken)
            ?? throw new InvalidOperationException("Section not found.");

        await VerifyInstructorCanManageContent(instructorProfileId, section.CourseId, cancellationToken);

        var position = await dbContext.CourseLessons
            .Where(l => l.SectionId == sectionId)
            .MaxAsync(l => (int?)l.Position, cancellationToken) ?? 0;

        var lesson = new CourseLesson
        {
            Id = Guid.NewGuid(),
            SectionId = sectionId,
            Title = input.Title.Trim(),
            Description = input.Description?.Trim() ?? string.Empty,
            Content = input.Content?.Trim() ?? string.Empty,
            VideoUrl = input.VideoUrl?.Trim(),
            ExternalUrl = input.ExternalUrl?.Trim(),
            ResourceUrl = input.ResourceUrl?.Trim(),
            LessonType = input.LessonType ?? LessonType.VideoLecture,
            DurationMinutes = input.DurationMinutes ?? 0,
            Position = position + 1,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.CourseLessons.Add(lesson);
        await dbContext.SaveChangesAsync(cancellationToken);
        return lesson;
    }

    public async Task<CourseLesson> UpdateLessonAsync(Guid instructorProfileId, Guid lessonId, InstructorLessonInput input, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section)
                .ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken)
            ?? throw new InvalidOperationException("Lesson not found.");

        await VerifyInstructorCanManageContent(instructorProfileId, lesson.Section.CourseId, cancellationToken);

        lesson.Title = input.Title.Trim();
        lesson.Description = input.Description?.Trim() ?? string.Empty;
        lesson.Content = input.Content?.Trim() ?? string.Empty;
        lesson.VideoUrl = input.VideoUrl?.Trim();
        lesson.ExternalUrl = input.ExternalUrl?.Trim();
        lesson.ResourceUrl = input.ResourceUrl?.Trim();
        lesson.LessonType = input.LessonType ?? LessonType.VideoLecture;
        lesson.DurationMinutes = input.DurationMinutes ?? 0;
        lesson.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return lesson;
    }

    public async Task<LessonResource> UploadResourceAsync(Guid instructorProfileId, Guid lessonId, InstructorResourceInput input, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons
            .Include(l => l.Section)
                .ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken)
            ?? throw new InvalidOperationException("Lesson not found.");

        await VerifyInstructorCanManageContent(instructorProfileId, lesson.Section.CourseId, cancellationToken);

        var resource = new LessonResource
        {
            Id = Guid.NewGuid(),
            LessonId = lessonId,
            Title = input.Title.Trim(),
            Url = input.FileUrl.Trim(),
            FilePath = input.FileUrl,
            ContentType = input.ContentType?.Trim() ?? string.Empty,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.LessonResources.Add(resource);
        await dbContext.SaveChangesAsync(cancellationToken);
        return resource;
    }

    public async Task<List<Course>> GetMyCoursesAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.InstructorCourseAssignments
            .Where(a => a.InstructorProfileId == instructorProfileId)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);

        return await dbContext.Courses
            .Where(c => courseIds.Contains(c.Id))
            .Include(c => c.Department)
            .Include(c => c.Category)
            .Include(c => c.Sections)
            .OrderByDescending(c => c.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Course?> GetCourseWithDetailsAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageContent(instructorProfileId, courseId, cancellationToken);

        return await dbContext.Courses
            .Include(c => c.Department)
            .Include(c => c.Category)
            .Include(c => c.Sections)
                .ThenInclude(s => s.Lessons)
            .Include(c => c.Instructors)
            .Include(c => c.Reviews)
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
    }

    private async Task VerifyInstructorCanManageCourse(Guid instructorProfileId, Guid? courseId, CancellationToken cancellationToken)
    {
        if (courseId.HasValue)
        {
            var assignment = await dbContext.InstructorCourseAssignments
                .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId.Value, cancellationToken);
            if (assignment is null)
                throw new InvalidOperationException("You are not authorized to manage this course.");
            if (!assignment.CanManageContent)
                throw new InvalidOperationException("You do not have permission to manage course content.");
        }
    }

    private async Task VerifyInstructorCanManageContent(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, courseId, cancellationToken);
    }

    private async Task<string> GenerateUniqueSlug(string title, CancellationToken cancellationToken)
    {
        var baseSlug = title.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace(".", "")
            .Replace("'", "")
            .Replace(",", "");
        var slug = baseSlug;
        var counter = 1;
        while (await dbContext.Courses.AnyAsync(c => c.Slug == slug, cancellationToken))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }
        return slug;
    }
}

public sealed record InstructorCourseInput
{
    public string Title { get; init; } = string.Empty;
    public string? ShortDescription { get; init; }
    public string? FullDescription { get; init; }
    public string? ThumbnailUrl { get; init; }
    public string? PromotionalVideoUrl { get; init; }
    public string? Keywords { get; init; }
    public string? Language { get; init; }
    public decimal? Price { get; init; }
    public decimal? DiscountPrice { get; init; }
    public int? DurationMinutes { get; init; }
    public CourseDifficulty? Difficulty { get; init; }
    public Guid DepartmentId { get; init; }
    public Guid CategoryId { get; init; }
    public Guid? SubcategoryId { get; init; }
    public Guid? AcademicProgramId { get; init; }
    public Guid? CourseTypeId { get; init; }
}

public sealed record InstructorSectionInput
{
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? LearningObjectivesJson { get; init; }
    public string? CompletionRequirementsJson { get; init; }
}

public sealed record InstructorLessonInput
{
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Content { get; init; }
    public string? VideoUrl { get; init; }
    public string? ExternalUrl { get; init; }
    public string? ResourceUrl { get; init; }
    public LessonType? LessonType { get; init; }
    public int? DurationMinutes { get; init; }
}

public sealed record InstructorResourceInput
{
    public Guid CourseId { get; init; }
    public Guid? SectionId { get; init; }
    public Guid? LessonId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string FileUrl { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public bool IsPublic { get; init; }
}