using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorStudentService(ApplicationDbContext dbContext, IEnrollmentService enrollmentService)
{
    public async Task<List<InstructorStudentDto>> GetEnrolledStudentsAsync(
        Guid instructorProfileId,
        Guid courseId,
        InstructorStudentFilter filter,
        CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);

        var query = dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Where(e => e.CourseId == courseId);

        if (filter.Status.HasValue) query = query.Where(e => e.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(e => e.Student.FirstName.Contains(filter.Search!) || e.Student.LastName.Contains(filter.Search!) || e.Student.Email.Contains(filter.Search!));

        var enrollments = await query
            .OrderByDescending(e => e.EnrolledAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        var studentIds = enrollments.Select(e => e.StudentUserId).Distinct().ToList();

        var progressMap = await GetProgressMapAsync(studentIds, courseId, cancellationToken);
        var gradeMap = await GetGradeMapAsync(studentIds, courseId, cancellationToken);
        var lastActivityMap = await GetLastActivityMapAsync(studentIds, courseId, cancellationToken);

        return enrollments.Select(e =>
        {
            progressMap.TryGetValue(e.StudentUserId, out var progress);
            gradeMap.TryGetValue(e.StudentUserId, out var grade);
            lastActivityMap.TryGetValue(e.StudentUserId, out var lastActivity);

            return new InstructorStudentDto
            {
                StudentId = e.StudentUserId,
                StudentName = $"{e.Student.FirstName} {e.Student.LastName}".Trim(),
                StudentEmail = e.Student.Email,
                EnrollmentId = e.Id,
                EnrollmentDate = e.EnrolledAtUtc,
                EnrollmentStatus = e.Status,
                ProgressPercent = progress?.WatchedPercent ?? 0,
                CompletedLessons = progress?.CompletedLessons ?? 0,
                TotalLessons = progress?.TotalLessons ?? 0,
                AverageGrade = grade?.AverageGrade,
                GradeCompletionStatus = grade?.GradeCompletionStatus,
                LastActivityAt = lastActivity
            };
        }).ToList();
    }

    public async Task<InstructorStudentDashboardDto> GetDashboardAsync(
        Guid instructorProfileId,
        Guid? courseId,
        CancellationToken cancellationToken)
    {
        var courseIds = await GetAuthorizedCourseIdsAsync(instructorProfileId, cancellationToken);
        if (courseId.HasValue)
        {
            await VerifyInstructorCanManageStudents(instructorProfileId, courseId.Value, cancellationToken);
            courseIds = courseIds.Where(id => id == courseId.Value).ToList();
        }

        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .ToListAsync(cancellationToken);
        var studentIds = enrollments.Select(e => e.StudentUserId).Distinct().ToList();
        var progressMap = await GetProgressMapAsync(studentIds, courseId, cancellationToken);
        var gradeMap = await GetGradeMapAsync(studentIds, courseId, cancellationToken);
        var lastActivityMap = await GetLastActivityMapAsync(studentIds, courseId, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        var active = enrollments.Count(e => e.Status == EnrollmentStatus.Active);
        var completed = enrollments.Count(e => e.Status == EnrollmentStatus.Completed);
        var inactive = enrollments.Count(e => e.Status is EnrollmentStatus.Suspended or EnrollmentStatus.Expired or EnrollmentStatus.Cancelled);
        var atRisk = enrollments.Count(e =>
        {
            progressMap.TryGetValue(e.StudentUserId, out var progress);
            lastActivityMap.TryGetValue(e.StudentUserId, out var lastActivity);
            return e.Status == EnrollmentStatus.Active
                && ((progress != null && progress.WatchedPercent < 20)
                    || (lastActivity.HasValue && (now - lastActivity.Value).TotalDays >= 14));
        });
        var averageProgress = enrollments.Count == 0
            ? 0
            : enrollments.Average(e => progressMap.TryGetValue(e.StudentUserId, out var p) ? p.WatchedPercent : 0);
        var averageGrade = enrollments.Count == 0
            ? 0
            : enrollments.Average(e => gradeMap.TryGetValue(e.StudentUserId, out var g) ? g.AverageGrade ?? 0 : 0);
        var pendingAttention = await dbContext.StudentFollowUpTasks.AsNoTracking()
            .CountAsync(t => courseIds.Contains(t.CourseId)
                && t.Status != StudentFollowUpStatus.Completed
                && t.Status != StudentFollowUpStatus.Cancelled, cancellationToken);

        var trend = await dbContext.Enrollments.AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .GroupBy(e => new { e.EnrolledAtUtc.Year, e.EnrolledAtUtc.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync(cancellationToken);

        return new InstructorStudentDashboardDto(
            enrollments.Count,
            active,
            inactive,
            atRisk,
            completed,
            Math.Round(averageProgress, 1),
            Math.Round(averageGrade, 1),
            pendingAttention,
            trend.Select(x => new InstructorStudentEnrollmentTrend(
                new DateTimeOffset(x.Year, x.Month, 1, 0, 0, 0, TimeSpan.Zero),
                x.Count)).ToList());
    }

    public async Task<List<StudentAcademicNote>> GetNotesAsync(Guid instructorProfileId, Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        await VerifyStudentScopeAsync(instructorProfileId, courseId, studentId, cancellationToken);
        var actorUserId = await GetInstructorUserIdAsync(instructorProfileId, cancellationToken);
        return await dbContext.StudentAcademicNotes.AsNoTracking()
            .Where(note => note.CourseId == courseId && note.StudentUserId == studentId && !note.IsArchived)
            .Where(note => note.Visibility == StudentNoteVisibility.CourseTeam || note.InstructorUserId == actorUserId)
            .OrderByDescending(note => note.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentAcademicNote> CreateNoteAsync(
        Guid instructorProfileId,
        Guid actorUserId,
        Guid courseId,
        Guid studentId,
        CreateStudentNoteRequest request,
        CancellationToken cancellationToken)
    {
        await VerifyStudentScopeAsync(instructorProfileId, courseId, studentId, cancellationToken);
        var note = new StudentAcademicNote
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            CourseId = courseId,
            InstructorUserId = actorUserId,
            Title = request.Title.Trim(),
            Subject = request.Subject?.Trim() ?? request.Title.Trim(),
            Content = request.Content.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? "General Academic Note" : request.Category.Trim(),
            RelatedLessonId = request.RelatedLessonId,
            RelatedAssessmentId = request.RelatedAssessmentId,
            FollowUpAtUtc = request.FollowUpAtUtc,
            Visibility = request.Visibility
        };
        dbContext.StudentAcademicNotes.Add(note);
        dbContext.StudentSupportActivities.Add(new StudentSupportActivity
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            CourseId = courseId,
            InstructorUserId = actorUserId,
            ActivityType = StudentSupportActivityType.AcademicNote,
            Summary = "Academic note created",
            Details = note.Title
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return note;
    }

    public async Task<bool> ArchiveNoteAsync(Guid instructorProfileId, Guid actorUserId, Guid courseId, Guid studentId, Guid noteId, CancellationToken cancellationToken)
    {
        await VerifyStudentScopeAsync(instructorProfileId, courseId, studentId, cancellationToken);
        var note = await dbContext.StudentAcademicNotes
            .SingleOrDefaultAsync(n => n.Id == noteId && n.CourseId == courseId && n.StudentUserId == studentId, cancellationToken);
        if (note is null) return false;
        if (note.InstructorUserId != actorUserId) throw new InvalidOperationException("Only the author may archive this academic note.");
        note.IsArchived = true;
        note.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<StudentFollowUpTask>> GetFollowUpsAsync(Guid instructorProfileId, Guid courseId, Guid? studentId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);
        var query = dbContext.StudentFollowUpTasks.AsNoTracking()
            .Where(task => task.CourseId == courseId);
        if (studentId.HasValue) query = query.Where(task => task.StudentUserId == studentId.Value);
        return await query.OrderBy(task => task.Status)
            .ThenBy(task => task.DueAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentFollowUpTask> CreateFollowUpAsync(
        Guid instructorProfileId,
        Guid actorUserId,
        Guid courseId,
        Guid studentId,
        CreateStudentFollowUpRequest request,
        CancellationToken cancellationToken)
    {
        await VerifyStudentScopeAsync(instructorProfileId, courseId, studentId, cancellationToken);
        var task = new StudentFollowUpTask
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            CourseId = courseId,
            InstructorUserId = actorUserId,
            AssignedToInstructorUserId = request.AssignedToInstructorUserId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Priority = request.Priority,
            Status = StudentFollowUpStatus.Open,
            DueAtUtc = request.DueAtUtc
        };
        dbContext.StudentFollowUpTasks.Add(task);
        dbContext.StudentSupportActivities.Add(new StudentSupportActivity
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            CourseId = courseId,
            InstructorUserId = actorUserId,
            ActivityType = StudentSupportActivityType.FollowUp,
            Summary = "Follow-up task created",
            Details = task.Title
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return task;
    }

    public async Task<StudentFollowUpTask?> CompleteFollowUpAsync(Guid instructorProfileId, Guid courseId, Guid taskId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);
        var task = await dbContext.StudentFollowUpTasks
            .SingleOrDefaultAsync(t => t.Id == taskId && t.CourseId == courseId, cancellationToken);
        if (task is null) return null;
        task.Status = StudentFollowUpStatus.Completed;
        task.CompletedAtUtc = DateTimeOffset.UtcNow;
        task.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return task;
    }

    public async Task<List<StudentRiskIndicator>> RecalculateRiskIndicatorsAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId && e.Status == EnrollmentStatus.Active)
            .ToListAsync(cancellationToken);
        var studentIds = enrollments.Select(e => e.StudentUserId).ToList();
        var progressMap = await GetProgressMapAsync(studentIds, courseId, cancellationToken);
        var gradeMap = await GetGradeMapAsync(studentIds, courseId, cancellationToken);
        var lastActivityMap = await GetLastActivityMapAsync(studentIds, courseId, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        var indicators = new List<StudentRiskIndicator>();
        foreach (var enrollment in enrollments)
        {
            progressMap.TryGetValue(enrollment.StudentUserId, out var progress);
            gradeMap.TryGetValue(enrollment.StudentUserId, out var grade);
            lastActivityMap.TryGetValue(enrollment.StudentUserId, out var lastActivity);

            var progressPercent = progress?.WatchedPercent ?? 0;
            var inactiveDays = lastActivity.HasValue ? Math.Max(0, (int)(now - lastActivity.Value).TotalDays) : 0;
            var reasons = new List<string>();
            if (inactiveDays >= 14) reasons.Add($"No meaningful learning activity recorded for {inactiveDays} days.");
            if (progressPercent < 20) reasons.Add($"Course progress is {progressPercent:0.0}%.");
            if (grade?.AverageGrade is >= 0 and < 60) reasons.Add($"Average assessment grade is {grade.AverageGrade:0.0}%.");
            if (reasons.Count == 0) continue;

            var level = reasons.Count >= 3 || inactiveDays >= 30
                ? StudentRiskLevel.High
                : reasons.Count >= 2
                    ? StudentRiskLevel.Medium
                    : StudentRiskLevel.Low;

            var existing = await dbContext.StudentRiskIndicators
                .Where(i => i.CourseId == courseId && i.StudentUserId == enrollment.StudentUserId)
                .OrderByDescending(i => i.CalculatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            if (existing is not null && existing.ResolutionStatus == StudentRiskResolutionStatus.Resolved) continue;

            var indicator = new StudentRiskIndicator
            {
                Id = Guid.NewGuid(),
                StudentUserId = enrollment.StudentUserId,
                CourseId = courseId,
                RiskLevel = level,
                ProgressPercent = progressPercent,
                AverageGrade = grade?.AverageGrade,
                InactiveDays = inactiveDays,
                ReasonsJson = System.Text.Json.JsonSerializer.Serialize(reasons),
                CalculatedAtUtc = now,
                ResolutionStatus = existing?.ResolutionStatus == StudentRiskResolutionStatus.Reviewed
                    ? StudentRiskResolutionStatus.Open
                    : StudentRiskResolutionStatus.Open
            };
            dbContext.StudentRiskIndicators.Add(indicator);
            indicators.Add(indicator);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return indicators;
    }

    public async Task<List<StudentRiskIndicator>> GetRiskIndicatorsAsync(Guid instructorProfileId, Guid courseId, Guid? studentId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);
        var query = dbContext.StudentRiskIndicators.AsNoTracking()
            .Where(i => i.CourseId == courseId);
        if (studentId.HasValue) query = query.Where(i => i.StudentUserId == studentId.Value);
        return await query.OrderByDescending(i => i.CalculatedAtUtc).ToListAsync(cancellationToken);
    }

    public async Task<StudentRiskIndicator?> ReviewRiskAsync(Guid instructorProfileId, Guid actorUserId, Guid courseId, Guid indicatorId, bool resolve, string? note, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);
        var indicator = await dbContext.StudentRiskIndicators
            .SingleOrDefaultAsync(i => i.Id == indicatorId && i.CourseId == courseId, cancellationToken);
        if (indicator is null) return null;
        indicator.ReviewedAtUtc = DateTimeOffset.UtcNow;
        indicator.ReviewedByUserId = actorUserId;
        indicator.ResolutionStatus = resolve ? StudentRiskResolutionStatus.Resolved : StudentRiskResolutionStatus.Reviewed;
        indicator.ResolvedAtUtc = resolve ? DateTimeOffset.UtcNow : null;
        indicator.ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await dbContext.SaveChangesAsync(cancellationToken);
        return indicator;
    }

    public async Task<List<StudentSupportActivity>> GetSupportTimelineAsync(Guid instructorProfileId, Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        await VerifyStudentScopeAsync(instructorProfileId, courseId, studentId, cancellationToken);
        return await dbContext.StudentSupportActivities.AsNoTracking()
            .Where(a => a.CourseId == courseId && a.StudentUserId == studentId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<Enrollment?> TransitionEnrollmentAsync(
        Guid instructorProfileId,
        Guid actorUserId,
        Guid courseId,
        Guid studentId,
        Guid enrollmentId,
        EnrollmentStatus target,
        string? reason,
        CancellationToken cancellationToken)
    {
        await VerifyStudentScopeAsync(instructorProfileId, courseId, studentId, cancellationToken);
        var enrollment = await dbContext.Enrollments
            .SingleOrDefaultAsync(e => e.Id == enrollmentId && e.CourseId == courseId && e.StudentUserId == studentId, cancellationToken);
        if (enrollment is null) return null;
        var previousStatus = enrollment.Status;
        await enrollmentService.TransitionAsync(enrollment, target, actorUserId, reason?.Trim(), cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        dbContext.StudentEnrollmentActionLogs.Add(new StudentEnrollmentActionLog
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollment.Id,
            ActorUserId = actorUserId,
            Action = $"Instructor transition to {target}",
            PreviousStatus = previousStatus.ToString(),
            NewStatus = target.ToString(),
            Note = reason?.Trim()
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return enrollment;
    }

    private async Task<List<Guid>> GetAuthorizedCourseIdsAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == instructorProfileId && a.CanManageStudents)
            .Select(a => a.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private async Task VerifyStudentScopeAsync(Guid instructorProfileId, Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);
        var enrolled = await dbContext.Enrollments.AsNoTracking()
            .AnyAsync(e => e.CourseId == courseId && e.StudentUserId == studentId, cancellationToken);
        if (!enrolled) throw new InvalidOperationException("The student is not enrolled in this authorized course.");
    }

    private async Task<Guid> GetInstructorUserIdAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var userId = await dbContext.InstructorProfiles.AsNoTracking()
            .Where(p => p.Id == instructorProfileId)
            .Select(p => p.UserId)
            .SingleOrDefaultAsync(cancellationToken);
        return userId is null || userId.Value == Guid.Empty
            ? throw new InvalidOperationException("Instructor profile is not linked to a user.")
            : userId.Value;
    }

    public async Task<int> CountEnrolledStudentsAsync(Guid instructorProfileId, Guid courseId, InstructorStudentFilter filter, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);

        var query = dbContext.Enrollments
            .Where(e => e.CourseId == courseId);

        if (filter.Status.HasValue) query = query.Where(e => e.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(e => e.Student.FirstName.Contains(filter.Search!) || e.Student.LastName.Contains(filter.Search!) || e.Student.Email.Contains(filter.Search!));

        return await query.CountAsync(cancellationToken);
    }

    public async Task<InstructorStudentDetailDto?> GetStudentDetailAsync(Guid instructorProfileId, Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);

        var enrollment = await dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.CourseId == courseId && e.StudentUserId == studentId, cancellationToken);

        if (enrollment is null) return null;

        var progress = await GetStudentProgressAsync(studentId, courseId, cancellationToken);
        var grades = await GetStudentGradesAsync(studentId, courseId, cancellationToken);
        var submissions = await GetStudentSubmissionsAsync(studentId, courseId, cancellationToken);
        var liveClassAttendance = await GetLiveClassAttendanceAsync(studentId, courseId, cancellationToken);
        var lastActivity = await GetLastActivityAsync(studentId, courseId, cancellationToken);

        return new InstructorStudentDetailDto
        {
            StudentId = enrollment.StudentUserId,
            StudentName = $"{enrollment.Student.FirstName} {enrollment.Student.LastName}".Trim(),
            StudentEmail = enrollment.Student.Email,
            EnrollmentId = enrollment.Id,
            EnrollmentDate = enrollment.EnrolledAtUtc,
            EnrollmentStatus = enrollment.Status,
            EnrollmentMethod = enrollment.Method,
            AmountPaid = enrollment.AmountPaid,
            Currency = enrollment.Currency,
            Progress = progress,
            Grades = grades,
            Submissions = submissions,
            LiveClassAttendance = liveClassAttendance,
            LastActivityAt = lastActivity
        };
    }

    public async Task<List<InstructorCourseStudentSummary>> GetAllCourseStudentsSummaryAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.InstructorCourseAssignments
            .Where(a => a.InstructorProfileId == instructorProfileId && a.CanManageStudents)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);

        var enrollments = await dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Where(e => courseIds.Contains(e.CourseId))
            .ToListAsync(cancellationToken);

        var studentIds = enrollments.Select(e => e.StudentUserId).Distinct().ToList();
        var progressMap = await GetProgressMapAsync(studentIds, null, cancellationToken);
        var gradeMap = await GetGradeMapAsync(studentIds, null, cancellationToken);

        return enrollments.GroupBy(e => e.CourseId).Select(g =>
        {
            var course = g.First().Course;
            var courseEnrollments = g.ToList();
            var totalStudents = courseEnrollments.Count;
            var activeStudents = courseEnrollments.Count(e => e.Status == EnrollmentStatus.Active);
            var completedStudents = courseEnrollments.Count(e => e.Status == EnrollmentStatus.Completed);
            var avgProgress = courseEnrollments.Any()
                ? courseEnrollments.Average(e => progressMap.TryGetValue(e.StudentUserId, out var p) ? p.WatchedPercent : 0)
                : 0;
            var avgGrade = courseEnrollments.Any()
                ? courseEnrollments.Average(e => gradeMap.TryGetValue(e.StudentUserId, out var gr) ? gr.AverageGrade ?? 0 : 0)
                : 0;

            return new InstructorCourseStudentSummary(
                course.Id,
                course.Title,
                totalStudents,
                activeStudents,
                completedStudents,
                Math.Round(avgProgress, 1),
                Math.Round(avgGrade, 1)
            );
        }).ToList();
    }

    private async Task VerifyInstructorCanManageStudents(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId, cancellationToken);
        if (assignment is null)
            throw new InvalidOperationException("You are not authorized to manage students in this course.");
        if (!assignment.CanManageStudents)
            throw new InvalidOperationException("You do not have permission to manage students in this course.");
    }

    private async Task<Dictionary<Guid, StudentProgressSummary>> GetProgressMapAsync(List<Guid> studentIds, Guid? courseId, CancellationToken cancellationToken)
    {
        var query = dbContext.LessonProgress
            .Where(lp => studentIds.Contains(lp.StudentUserId));

        if (courseId.HasValue)
        {
            var lessonIds = await dbContext.CourseLessons
                .Where(l => l.Section.CourseId == courseId.Value)
                .Select(l => l.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(lp => lessonIds.Contains(lp.LessonId));
        }

        var progress = await query
            .GroupBy(lp => lp.StudentUserId)
            .Select(g => new StudentProgressSummary(
                g.Key,
                (decimal)g.Average(lp => lp.WatchedPercent),
                g.Count(lp => lp.WatchedPercent >= 100 || lp.CompletedAtUtc != default),
                g.Count()
            ))
            .ToDictionaryAsync(p => p.StudentId, cancellationToken);

        return progress;
    }

    private async Task<Dictionary<Guid, StudentGradeSummary>> GetGradeMapAsync(List<Guid> studentIds, Guid? courseId, CancellationToken cancellationToken)
    {
        var query = dbContext.StudentCourseGrades
            .Where(g => studentIds.Contains(g.StudentUserId));

        if (courseId.HasValue) query = query.Where(g => g.CourseId == courseId.Value);

        var grades = await query
            .GroupBy(g => g.StudentUserId)
            .Select(g => new StudentGradeSummary(
                g.Key,
                g.Average(gr => gr.FinalPercentage),
                g.Max(gr => gr.CompletionStatus)
            ))
            .ToDictionaryAsync(p => p.StudentId, cancellationToken);

        return grades;
    }

    private async Task<Dictionary<Guid, DateTimeOffset?>> GetLastActivityMapAsync(List<Guid> studentIds, Guid? courseId, CancellationToken cancellationToken)
    {
        var query = dbContext.LessonProgress
            .Where(lp => studentIds.Contains(lp.StudentUserId) && lp.LastAccessedAtUtc.HasValue);

        if (courseId.HasValue)
        {
            var lessonIds = await dbContext.CourseLessons
                .Where(l => l.Section.CourseId == courseId.Value)
                .Select(l => l.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(lp => lessonIds.Contains(lp.LessonId));
        }

        var lastActivities = await query
            .GroupBy(lp => lp.StudentUserId)
            .Select(g => new { StudentId = g.Key, LastActivity = g.Max(lp => lp.LastAccessedAtUtc) })
            .ToDictionaryAsync(x => x.StudentId, x => x.LastActivity, cancellationToken);

        return lastActivities;
    }

    private async Task<StudentProgressDetail> GetStudentProgressAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var lessonIds = await dbContext.CourseLessons
            .Where(l => l.Section.CourseId == courseId)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        var progress = await dbContext.LessonProgress
            .Where(lp => lp.StudentUserId == studentId && lessonIds.Contains(lp.LessonId))
            .ToListAsync(cancellationToken);

        var total = lessonIds.Count;
        var completed = progress.Count(p => p.WatchedPercent >= 100 || p.CompletedAtUtc != default);
        var watchedPercent = progress.Any() ? progress.Average(p => p.WatchedPercent) : 0;

        var lessonDetails = progress.Select(p => new LessonProgressDetail(
            p.LessonId,
            p.Lesson?.Title ?? "Unknown",
            p.WatchedPercent >= 100 || p.CompletedAtUtc != default,
            (decimal)p.WatchedPercent,
            p.LastAccessedAtUtc
        )).ToList();

        return new StudentProgressDetail(
            total,
            completed,
            total > 0 ? Math.Round((decimal)completed / total * 100, 1) : 0,
            Math.Round((decimal)watchedPercent, 1),
            lessonDetails
        );
    }

    private async Task<List<StudentGradeDetail>> GetStudentGradesAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var grades = await dbContext.StudentCourseGrades
            .Where(g => g.StudentUserId == studentId && g.CourseId == courseId)
            .Include(g => g.Course)
            .ToListAsync(cancellationToken);

        return grades.Select(g => new StudentGradeDetail(
            g.CourseId,
            g.Course?.Title ?? "Unknown",
            g.FinalPercentage,
            g.LetterGrade,
            g.GpaPoints,
            g.CompletionStatus,
            g.ManualAdjustmentPercent
        )).ToList();
    }

    private async Task<List<StudentSubmissionDetail>> GetStudentSubmissionsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var submissions = await dbContext.AssignmentSubmissions
            .Include(s => s.Assignment)
            .Where(s => s.StudentUserId == studentId && s.Assignment.CourseId == courseId)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync(cancellationToken);

        return submissions.Select(s => new StudentSubmissionDetail(
            s.AssignmentId,
            s.Assignment.Title,
            s.SubmittedAtUtc,
            s.Status,
            s.Score,
            s.Assignment.MaxScore,
            s.Feedback
        )).ToList();
    }

    private async Task<List<LiveClassAttendanceDetail>> GetLiveClassAttendanceAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var liveClassIds = await dbContext.LiveClasses
            .Where(lc => lc.CourseId == courseId)
            .Select(lc => lc.Id)
            .ToListAsync(cancellationToken);

        var attendance = await dbContext.LiveClassAttendees
            .Include(a => a.LiveClass)
            .Where(a => a.StudentUserId == studentId && liveClassIds.Contains(a.LiveClassId))
            .OrderByDescending(a => a.JoinedAtUtc)
            .ToListAsync(cancellationToken);

        return attendance.Select(a => new LiveClassAttendanceDetail(
            a.LiveClassId,
            a.LiveClass.Title,
            a.LiveClass.ScheduledAtUtc,
            a.JoinedAtUtc,
            a.LeftAtUtc,
            a.DurationSeconds / 60,
            a.Completed
        )).ToList();
    }

    private async Task<DateTimeOffset?> GetLastActivityAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var lessonIds = await dbContext.CourseLessons
            .Where(l => l.Section.CourseId == courseId)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        return await dbContext.LessonProgress
            .Where(lp => lp.StudentUserId == studentId && lessonIds.Contains(lp.LessonId) && lp.LastAccessedAtUtc.HasValue)
            .MaxAsync(lp => lp.LastAccessedAtUtc, cancellationToken);
    }
}

public sealed record CreateStudentNoteRequest(
    string Title,
    string Content,
    string? Subject = null,
    string? Category = null,
    StudentNoteVisibility Visibility = StudentNoteVisibility.PrivateInstructor,
    Guid? RelatedLessonId = null,
    Guid? RelatedAssessmentId = null,
    DateTimeOffset? FollowUpAtUtc = null);

public sealed record CreateStudentFollowUpRequest(
    string Title,
    string? Description,
    StudentFollowUpPriority Priority,
    DateTimeOffset? DueAtUtc,
    Guid? AssignedToInstructorUserId = null);

public sealed record InstructorStudentEnrollmentTrend(DateTimeOffset Month, int EnrollmentCount);

public sealed record InstructorStudentDashboardDto(
    int TotalEnrolledStudents,
    int ActiveStudents,
    int InactiveStudents,
    int StudentsAtRisk,
    int CompletedStudents,
    decimal AverageCourseProgress,
    decimal AverageAssessmentScore,
    int PendingInstructorAttention,
    IReadOnlyCollection<InstructorStudentEnrollmentTrend> EnrollmentTrend);

public sealed record InstructorStudentFilter
{
    public EnrollmentStatus? Status { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    public InstructorStudentFilter(EnrollmentStatus? status = null, string? search = null, int page = 1, int pageSize = 20)
    {
        Status = status;
        Search = search;
        Page = page;
        PageSize = pageSize;
    }
}

public sealed class InstructorStudentDto
{
    public Guid StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public Guid EnrollmentId { get; init; }
    public DateTimeOffset EnrollmentDate { get; init; }
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public EnrollmentStatus EnrollmentStatus { get; init; }
    public decimal ProgressPercent { get; init; }
    public int CompletedLessons { get; init; }
    public int TotalLessons { get; init; }
    public decimal? AverageGrade { get; init; }
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public GradeCompletionStatus? GradeCompletionStatus { get; init; }
    public DateTimeOffset? LastActivityAt { get; init; }
}

public sealed class InstructorStudentDetailDto
{
    public Guid StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public Guid EnrollmentId { get; init; }
    public DateTimeOffset EnrollmentDate { get; init; }
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public EnrollmentStatus EnrollmentStatus { get; init; }
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public EnrollmentMethod EnrollmentMethod { get; init; }
    public decimal AmountPaid { get; init; }
    public string Currency { get; init; } = string.Empty;
    public StudentProgressDetail Progress { get; init; } = null!;
    public List<StudentGradeDetail> Grades { get; init; } = new();
    public List<StudentSubmissionDetail> Submissions { get; init; } = new();
    public List<LiveClassAttendanceDetail> LiveClassAttendance { get; init; } = new();
    public DateTimeOffset? LastActivityAt { get; init; }
}

public sealed class StudentProgressSummary
{
    public Guid StudentId { get; init; }
    public decimal WatchedPercent { get; init; }
    public int CompletedLessons { get; init; }
    public int TotalLessons { get; init; }

    public StudentProgressSummary(Guid studentId, decimal watchedPercent, int completedLessons, int totalLessons)
    {
        StudentId = studentId;
        WatchedPercent = watchedPercent;
        CompletedLessons = completedLessons;
        TotalLessons = totalLessons;
    }
}

public sealed class StudentGradeSummary
{
    public Guid StudentId { get; init; }
    public decimal? AverageGrade { get; init; }
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public GradeCompletionStatus? GradeCompletionStatus { get; init; }

    public StudentGradeSummary(Guid studentId, decimal? averageGrade, GradeCompletionStatus? gradeCompletionStatus)
    {
        StudentId = studentId;
        AverageGrade = averageGrade;
        GradeCompletionStatus = gradeCompletionStatus;
    }
}

public sealed class StudentProgressDetail
{
    public int TotalLessons { get; init; }
    public int CompletedLessons { get; init; }
    public decimal OverallProgress { get; init; }
    public decimal AverageWatchedPercent { get; init; }
    public List<LessonProgressDetail> Lessons { get; init; } = new();

    public StudentProgressDetail(int totalLessons, int completedLessons, decimal overallProgress, decimal averageWatchedPercent, List<LessonProgressDetail> lessons)
    {
        TotalLessons = totalLessons;
        CompletedLessons = completedLessons;
        OverallProgress = overallProgress;
        AverageWatchedPercent = averageWatchedPercent;
        Lessons = lessons;
    }
}

public sealed class LessonProgressDetail
{
    public Guid LessonId { get; init; }
    public string LessonTitle { get; init; } = string.Empty;
    public bool IsCompleted { get; init; }
    public decimal WatchedPercent { get; init; }
    public DateTimeOffset? LastAccessedAt { get; init; }

    public LessonProgressDetail(Guid lessonId, string lessonTitle, bool isCompleted, decimal watchedPercent, DateTimeOffset? lastAccessedAt)
    {
        LessonId = lessonId;
        LessonTitle = lessonTitle;
        IsCompleted = isCompleted;
        WatchedPercent = watchedPercent;
        LastAccessedAt = lastAccessedAt;
    }
}

public sealed class StudentGradeDetail
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public decimal FinalPercentage { get; init; }
    public string? LetterGrade { get; init; }
    public decimal? GpaPoints { get; init; }
    public GradeCompletionStatus GradeCompletionStatus { get; init; }
    public decimal? ManualAdjustment { get; init; }

    public StudentGradeDetail(Guid courseId, string courseTitle, decimal finalPercentage, string? letterGrade, decimal? gpaPoints, GradeCompletionStatus gradeCompletionStatus, decimal? manualAdjustment)
    {
        CourseId = courseId;
        CourseTitle = courseTitle;
        FinalPercentage = finalPercentage;
        LetterGrade = letterGrade;
        GpaPoints = gpaPoints;
        GradeCompletionStatus = gradeCompletionStatus;
        ManualAdjustment = manualAdjustment;
    }
}

public sealed class StudentSubmissionDetail
{
    public Guid AssignmentId { get; init; }
    public string AssignmentTitle { get; init; } = string.Empty;
    public DateTimeOffset SubmittedAt { get; init; }
    public AssignmentSubmissionStatus Status { get; init; }
    public decimal? Score { get; init; }
    public decimal MaxScore { get; init; }
    public string? Feedback { get; init; }

    public StudentSubmissionDetail(Guid assignmentId, string assignmentTitle, DateTimeOffset submittedAt, AssignmentSubmissionStatus status, decimal? score, decimal maxScore, string? feedback)
    {
        AssignmentId = assignmentId;
        AssignmentTitle = assignmentTitle;
        SubmittedAt = submittedAt;
        Status = status;
        Score = score;
        MaxScore = maxScore;
        Feedback = feedback;
    }
}

public sealed class LiveClassAttendanceDetail
{
    public Guid LiveClassId { get; init; }
    public string LiveClassTitle { get; init; } = string.Empty;
    public DateTimeOffset ScheduledAt { get; init; }
    public DateTimeOffset JoinedAt { get; init; }
    public DateTimeOffset? LeftAt { get; init; }
    public int DurationMinutes { get; init; }
    public bool Completed { get; init; }

    public LiveClassAttendanceDetail(Guid liveClassId, string liveClassTitle, DateTimeOffset scheduledAt, DateTimeOffset joinedAt, DateTimeOffset? leftAt, int durationMinutes, bool completed)
    {
        LiveClassId = liveClassId;
        LiveClassTitle = liveClassTitle;
        ScheduledAt = scheduledAt;
        JoinedAt = joinedAt;
        LeftAt = leftAt;
        DurationMinutes = durationMinutes;
        Completed = completed;
    }
}

public sealed class InstructorCourseStudentSummary
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public int TotalStudents { get; init; }
    public int ActiveStudents { get; init; }
    public int CompletedStudents { get; init; }
    public decimal AverageProgress { get; init; }
    public decimal AverageGrade { get; init; }

    public InstructorCourseStudentSummary(Guid courseId, string courseTitle, int totalStudents, int activeStudents, int completedStudents, decimal averageProgress, decimal averageGrade)
    {
        CourseId = courseId;
        CourseTitle = courseTitle;
        TotalStudents = totalStudents;
        ActiveStudents = activeStudents;
        CompletedStudents = completedStudents;
        AverageProgress = averageProgress;
        AverageGrade = averageGrade;
    }
}