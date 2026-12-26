using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Learning;
using AlphaMedicalAcademy.Server.Services.Live;
using AlphaMedicalAcademy.Server.Services.Live.Providers;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class LiveClassService(ApplicationDbContext dbContext, MeetingProviderFactory providerFactory, ILearningEligibilityService eligibility)
{
    public async Task<LiveClass> CreateAsync(Guid instructorProfileId, InstructorLiveClassInput input, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, input.CourseId, cancellationToken);

        var parent = new LiveClass
        {
            Id = Guid.NewGuid(),
            CourseId = input.CourseId,
            SectionId = input.SectionId,
            InstructorProfileId = instructorProfileId,
            Title = input.Title.Trim(),
            Description = input.Description?.Trim(),
            ScheduledAtUtc = input.ScheduledAtUtc,
            DurationMinutes = input.DurationMinutes,
            MaxAttendees = input.MaxAttendees,
            TimeZone = string.IsNullOrWhiteSpace(input.TimeZone) ? "UTC" : input.TimeZone.Trim(),
            Provider = ParseProvider(input.Provider),
            AccessPolicy = ParseAccess(input.AccessPolicy),
            JoinInstructions = input.JoinInstructions?.Trim(),
            RecurrenceRule = input.RecurrenceRule?.Trim(),
            ReminderMinutes = input.ReminderMinutes,
            RecordingRetentionDays = input.RecordingRetentionDays,
            Status = LiveClassStatus.Scheduled,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        await ProvisionMeetingAsync(parent, input.MeetingUrl, input.MeetingPassword, cancellationToken);

        dbContext.LiveClasses.Add(parent);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(input.RecurrenceRule))
        {
            var occurrences = RecurrenceRule.Expand(input.RecurrenceRule, input.ScheduledAtUtc);
            foreach (var occurrence in occurrences.Skip(1))
            {
                var child = new LiveClass
                {
                    Id = Guid.NewGuid(),
                    CourseId = parent.CourseId,
                    SectionId = parent.SectionId,
                    InstructorProfileId = parent.InstructorProfileId,
                    Title = parent.Title,
                    Description = parent.Description,
                    ScheduledAtUtc = occurrence,
                    DurationMinutes = parent.DurationMinutes,
                    MaxAttendees = parent.MaxAttendees,
                    TimeZone = parent.TimeZone,
                    Provider = parent.Provider,
                    ProviderMeetingId = parent.ProviderMeetingId,
                    AccessPolicy = parent.AccessPolicy,
                    JoinInstructions = parent.JoinInstructions,
                    ReminderMinutes = parent.ReminderMinutes,
                    RecordingRetentionDays = parent.RecordingRetentionDays,
                    MeetingUrl = parent.MeetingUrl,
                    MeetingPassword = parent.MeetingPassword,
                    IsProvisioned = parent.IsProvisioned,
                    RecurrenceParentId = parent.Id,
                    Status = LiveClassStatus.Scheduled,
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                dbContext.LiveClasses.Add(child);
            }
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return parent;
    }

    public async Task<LiveClass> UpdateAsync(Guid instructorProfileId, Guid liveClassId, InstructorLiveClassInput input, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses
            .Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");

        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);

        liveClass.Title = input.Title.Trim();
        liveClass.Description = input.Description?.Trim();
        liveClass.ScheduledAtUtc = input.ScheduledAtUtc;
        liveClass.DurationMinutes = input.DurationMinutes;
        liveClass.MaxAttendees = input.MaxAttendees;
        liveClass.TimeZone = string.IsNullOrWhiteSpace(input.TimeZone) ? "UTC" : input.TimeZone.Trim();
        liveClass.Provider = ParseProvider(input.Provider);
        liveClass.AccessPolicy = ParseAccess(input.AccessPolicy);
        liveClass.JoinInstructions = input.JoinInstructions?.Trim();
        liveClass.ReminderMinutes = input.ReminderMinutes;
        liveClass.RecordingRetentionDays = input.RecordingRetentionDays;
        if (!string.IsNullOrWhiteSpace(input.MeetingUrl))
        {
            liveClass.MeetingUrl = input.MeetingUrl.Trim();
            liveClass.MeetingPassword = input.MeetingPassword?.Trim();
            liveClass.IsProvisioned = true;
        }
        liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return liveClass;
    }

    public async Task<LiveClass> RescheduleAsync(Guid instructorProfileId, Guid liveClassId, DateTimeOffset newStartUtc, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses
            .Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");

        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);

        if (liveClass.Status is LiveClassStatus.Completed or LiveClassStatus.Cancelled)
            throw new InvalidOperationException("A completed or cancelled class cannot be rescheduled.");

        liveClass.ScheduledAtUtc = newStartUtc;
        liveClass.ReminderSent = false;
        liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return liveClass;
    }

    public async Task<LiveClass> StartAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        if (liveClass.Status != LiveClassStatus.Scheduled)
            throw new InvalidOperationException("Only scheduled live classes can be started.");
        liveClass.Status = LiveClassStatus.Live;
        liveClass.StartedAtUtc = DateTimeOffset.UtcNow;
        liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return liveClass;
    }

    public async Task<LiveClass> EndAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        if (liveClass.Status != LiveClassStatus.Live)
            throw new InvalidOperationException("Only live classes can be ended.");
        liveClass.Status = LiveClassStatus.Completed;
        liveClass.EndedAtUtc = DateTimeOffset.UtcNow;
        liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return liveClass;
    }

    public async Task<LiveClass> CancelAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        liveClass.Status = LiveClassStatus.Cancelled;
        liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return liveClass;
    }

    public async Task DeleteAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        dbContext.LiveClasses.Remove(liveClass);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<LiveClass>> GetByCourseAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, courseId, cancellationToken);
        return await dbContext.LiveClasses
            .Where(lc => lc.CourseId == courseId)
            .OrderBy(lc => lc.ScheduledAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<LiveClass?> GetByIdAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses
            .Include(lc => lc.Course)
            .Include(lc => lc.Section)
            .Include(lc => lc.InstructorProfile)
            .Include(lc => lc.Attendees).ThenInclude(a => a.Student)
            .Include(lc => lc.Recordings)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken);
        if (liveClass is null) return null;
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        return liveClass;
    }

    public async Task<List<LiveClassAttendee>> GetAttendeesAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        return await dbContext.LiveClassAttendees
            .Include(a => a.Student)
            .Where(a => a.LiveClassId == liveClassId)
            .OrderBy(a => a.JoinedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<LiveClassRegistration>> GetRegistrationsAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        return await dbContext.LiveClassRegistrations
            .Include(r => r.Student)
            .Where(r => r.LiveClassId == liveClassId)
            .OrderBy(r => r.RegisteredAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<LiveClass>> GetUpcomingAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.InstructorCourseAssignments
            .Where(a => a.InstructorProfileId == instructorProfileId)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);
        return await dbContext.LiveClasses
            .Where(lc => courseIds.Contains(lc.CourseId) && lc.Status == LiveClassStatus.Scheduled && lc.ScheduledAtUtc >= DateTimeOffset.UtcNow)
            .OrderBy(lc => lc.ScheduledAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
    }

    // ---- Recordings ----

    public async Task<LiveClassRecording> AddRecordingAsync(Guid instructorProfileId, Guid liveClassId, string? url, string? password, int durationSeconds, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);

        var recording = new LiveClassRecording
        {
            Id = Guid.NewGuid(),
            LiveClassId = liveClassId,
            Url = url?.Trim(),
            Password = password?.Trim(),
            DurationSeconds = durationSeconds,
            RetentionUntilUtc = liveClass.RecordingRetentionDays.HasValue
                ? DateTimeOffset.UtcNow.AddDays(liveClass.RecordingRetentionDays.Value)
                : null,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.LiveClassRecordings.Add(recording);
        liveClass.IsRecorded = true;
        if (!string.IsNullOrWhiteSpace(url)) liveClass.RecordingUrl = url.Trim();
        if (!string.IsNullOrWhiteSpace(password)) liveClass.RecordingPassword = password.Trim();
        liveClass.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return recording;
    }

    public async Task<List<LiveClassRecording>> GetRecordingsAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        return await dbContext.LiveClassRecordings
            .Where(r => r.LiveClassId == liveClassId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    // ---- Student experience ----

    public async Task<List<LiveClass>> GetUpcomingForStudentAsync(Guid studentUserId, CancellationToken cancellationToken)
    {
        var enrolledCourseIds = await dbContext.Enrollments
            .Where(e => e.StudentUserId == studentUserId && e.Status == EnrollmentStatus.Active)
            .Select(e => e.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
        return await dbContext.LiveClasses
            .Where(lc => lc.Status == LiveClassStatus.Scheduled
                && lc.ScheduledAtUtc >= DateTimeOffset.UtcNow
                && (enrolledCourseIds.Contains(lc.CourseId) || lc.AccessPolicy == LiveClassAccessPolicy.Public))
            .OrderBy(lc => lc.ScheduledAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task<LiveClass?> GetDetailForStudentAsync(Guid studentUserId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses
            .Include(lc => lc.Course)
            .Include(lc => lc.InstructorProfile)
            .Include(lc => lc.Recordings)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken);
        if (liveClass is null) return null;
        if (!await IsStudentAuthorizedAsync(studentUserId, liveClass, cancellationToken)) return null;
        return liveClass;
    }

    public async Task<LiveClassAttendee?> JoinAsync(Guid studentUserId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        if (!await IsStudentAuthorizedAsync(studentUserId, liveClass, cancellationToken))
            throw new InvalidOperationException("You are not authorized to join this class.");

        await RegisterAsync(studentUserId, liveClassId, cancellationToken);

        var attendee = await dbContext.LiveClassAttendees
            .FirstOrDefaultAsync(a => a.LiveClassId == liveClassId && a.StudentUserId == studentUserId, cancellationToken);
        if (attendee is null)
        {
            attendee = new LiveClassAttendee
            {
                Id = Guid.NewGuid(),
                LiveClassId = liveClassId,
                StudentUserId = studentUserId,
                JoinedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.LiveClassAttendees.Add(attendee);
        }
        else
        {
            attendee.JoinedAtUtc = DateTimeOffset.UtcNow;
            attendee.LeftAtUtc = null;
            attendee.DurationSeconds = 0;
            attendee.Completed = false;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return attendee;
    }

    public async Task LeaveAsync(Guid studentUserId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var attendee = await dbContext.LiveClassAttendees
            .FirstOrDefaultAsync(a => a.LiveClassId == liveClassId && a.StudentUserId == studentUserId, cancellationToken);
        if (attendee is null) return;
        var now = DateTimeOffset.UtcNow;
        attendee.LeftAtUtc = now;
        attendee.DurationSeconds = (int)Math.Max(0, (now - attendee.JoinedAtUtc).TotalSeconds);
        attendee.Completed = true;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RegisterAsync(Guid studentUserId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.LiveClassRegistrations
            .AnyAsync(r => r.LiveClassId == liveClassId && r.StudentUserId == studentUserId, cancellationToken);
        if (exists) return;
        dbContext.LiveClassRegistrations.Add(new LiveClassRegistration
        {
            Id = Guid.NewGuid(),
            LiveClassId = liveClassId,
            StudentUserId = studentUserId,
            RegisteredAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<LiveClassAttendee>> GetAttendanceHistoryAsync(Guid studentUserId, CancellationToken cancellationToken)
    {
        return await dbContext.LiveClassAttendees
            .Include(a => a.LiveClass).ThenInclude(lc => lc!.Course)
            .Where(a => a.StudentUserId == studentUserId)
            .OrderByDescending(a => a.JoinedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<LiveClassDashboardResponse> GetInstructorDashboardAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.InstructorCourseAssignments
            .Where(a => a.InstructorProfileId == instructorProfileId)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);
        var classes = await dbContext.LiveClasses
            .Include(lc => lc.Course)
            .Include(lc => lc.Attendees)
            .Include(lc => lc.Registrations)
            .Include(lc => lc.Recordings)
            .Where(lc => courseIds.Contains(lc.CourseId))
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var upcoming = classes.Where(lc => lc.Status == LiveClassStatus.Scheduled && lc.ScheduledAtUtc >= now).ToList();
        var attendees = classes.SelectMany(lc => lc.Attendees).ToList();
        var uniqueAttendees = attendees.Select(attendee => attendee.StudentUserId).Distinct().Count();
        var completed = classes.Where(lc => lc.Status == LiveClassStatus.Completed).ToList();
        var totalTeachingMinutes = completed.Sum(lc =>
        {
            if (lc.StartedAtUtc.HasValue && lc.EndedAtUtc.HasValue)
                return (int)Math.Max(0, (lc.EndedAtUtc.Value - lc.StartedAtUtc.Value).TotalMinutes);
            return lc.DurationMinutes;
        });
        var averageAttendance = completed.Count == 0
            ? 0
            : Math.Round(completed.Average(lc =>
            {
                var registered = lc.Registrations.Count;
                return registered == 0 ? 0 : lc.Attendees.Count * 100d / registered;
            }), 1);
        var summaries = classes.OrderByDescending(lc => lc.ScheduledAtUtc).Take(12)
            .Select(lc => new LiveClassSummary(
                lc.Id, lc.CourseId, lc.Course?.Title ?? "Course",
                lc.Title, lc.ScheduledAtUtc, lc.DurationMinutes, lc.Status.ToString(),
                lc.Provider.ToString(), lc.IsProvisioned, lc.Registrations.Count,
                lc.Attendees.Count, lc.Attendees.Count(attendee => attendee.Completed),
                lc.Recordings.Count))
            .ToList();

        return new LiveClassDashboardResponse(
            classes.Count,
            upcoming.Count,
            classes.Count(lc => lc.Status == LiveClassStatus.Live),
            completed.Count,
            classes.Count(lc => lc.Status == LiveClassStatus.Cancelled),
            attendees.Count,
            uniqueAttendees,
            averageAttendance,
            totalTeachingMinutes,
            summaries);
    }

    public async Task<LiveClassAnalyticsResponse> GetClassAnalyticsAsync(Guid instructorProfileId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses
            .Include(lc => lc.Course)
            .Include(lc => lc.Attendees)
            .Include(lc => lc.Registrations)
            .Include(lc => lc.Recordings)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        await VerifyInstructorCanManageCourse(instructorProfileId, liveClass.CourseId, cancellationToken);
        var durationMinutes = liveClass.StartedAtUtc.HasValue && liveClass.EndedAtUtc.HasValue
            ? (int)Math.Max(0, (liveClass.EndedAtUtc.Value - liveClass.StartedAtUtc.Value).TotalMinutes)
            : liveClass.DurationMinutes;
        var averageAttendanceSeconds = liveClass.Attendees.Count == 0
            ? 0
            : (int)Math.Round(liveClass.Attendees.Average(attendee => (double)attendee.DurationSeconds));
        var attendanceRate = liveClass.Registrations.Count == 0
            ? 0
            : Math.Round(liveClass.Attendees.Count * 100d / liveClass.Registrations.Count, 1);
        return new LiveClassAnalyticsResponse(
            liveClass.Id,
            liveClass.Title,
            liveClass.Status.ToString(),
            liveClass.Registrations.Count,
            liveClass.Attendees.Count,
            liveClass.Attendees.Count(attendee => attendee.Completed),
            attendanceRate,
            durationMinutes,
            averageAttendanceSeconds,
            liveClass.Recordings.Count,
            liveClass.Recordings.Sum(recording => recording.DurationSeconds));
    }

    public async Task<List<LiveClassRecording>> GetRecordingsForStudentAsync(Guid studentUserId, Guid liveClassId, CancellationToken cancellationToken)
    {
        var liveClass = await dbContext.LiveClasses.Include(lc => lc.Course)
            .FirstOrDefaultAsync(lc => lc.Id == liveClassId, cancellationToken)
            ?? throw new InvalidOperationException("Live class not found.");
        if (!await IsStudentAuthorizedAsync(studentUserId, liveClass, cancellationToken))
            throw new InvalidOperationException("You are not authorized to view recordings for this class.");
        return await dbContext.LiveClassRecordings
            .Where(r => r.LiveClassId == liveClassId
                && (r.RetentionUntilUtc == null || r.RetentionUntilUtc > DateTimeOffset.UtcNow))
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    // ---- Reminders ----

    public async Task<int> DispatchDueRemindersAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var due = await dbContext.LiveClasses
            .Where(lc => lc.Status == LiveClassStatus.Scheduled
                && lc.ReminderMinutes != null
                && !lc.ReminderSent
                && lc.ScheduledAtUtc > now
                && lc.ScheduledAtUtc <= now.AddMinutes(lc.ReminderMinutes!.Value))
            .ToListAsync(cancellationToken);
        foreach (var liveClass in due) liveClass.ReminderSent = true;

        var registrations = await dbContext.LiveClassRegistrations
            .Where(r => due.Select(d => d.Id).Contains(r.LiveClassId) && r.ReminderSentAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var registration in registrations) registration.ReminderSentAtUtc = now;

        if (due.Count > 0) await dbContext.SaveChangesAsync(cancellationToken);
        return due.Count;
    }

    private async Task ProvisionMeetingAsync(LiveClass liveClass, string? manualUrl, string? manualPassword, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(manualUrl))
        {
            liveClass.MeetingUrl = manualUrl.Trim();
            liveClass.MeetingPassword = manualPassword?.Trim();
            liveClass.IsProvisioned = true;
            return;
        }

        var adapter = providerFactory.GetAdapter(liveClass.Provider);
        if (adapter is null || !adapter.IsConfigured)
        {
            liveClass.IsProvisioned = false;
            return;
        }

        var hostEmail = liveClass.InstructorProfile?.UserId.ToString();
        var result = await adapter.CreateMeetingAsync(
            new MeetingProvisionRequest(liveClass.Title, liveClass.ScheduledAtUtc, liveClass.DurationMinutes, liveClass.TimeZone, hostEmail),
            cancellationToken);
        if (result is null)
        {
            liveClass.IsProvisioned = false;
            return;
        }
        liveClass.ProviderMeetingId = result.MeetingId;
        liveClass.MeetingUrl = result.JoinUrl;
        liveClass.MeetingPassword = result.Password;
        liveClass.IsProvisioned = true;
    }

    private async Task<bool> IsStudentAuthorizedAsync(Guid studentUserId, LiveClass liveClass, CancellationToken cancellationToken)
    {
        if (liveClass.AccessPolicy == LiveClassAccessPolicy.Public) return true;
        if (liveClass.AccessPolicy == LiveClassAccessPolicy.InviteOnly)
            return await dbContext.LiveClassRegistrations.AnyAsync(r => r.LiveClassId == liveClass.Id && r.StudentUserId == studentUserId, cancellationToken);
        var result = await eligibility.CheckContentAccessAsync(studentUserId, liveClass.CourseId, cancellationToken);
        return result.CanAccessContent;
    }

    private static MeetingProvider ParseProvider(string? value) =>
        Enum.TryParse<MeetingProvider>(value, true, out var parsed) ? parsed : MeetingProvider.Zoom;

    private static LiveClassAccessPolicy ParseAccess(string? value) =>
        Enum.TryParse<LiveClassAccessPolicy>(value, true, out var parsed) ? parsed : LiveClassAccessPolicy.Enrolled;

    private async Task VerifyInstructorCanManageCourse(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId, cancellationToken);
        if (assignment is null)
            throw new InvalidOperationException("You are not authorized to manage live classes for this course.");
        if (!assignment.CanManageContent)
            throw new InvalidOperationException("You do not have permission to manage course content.");
    }
}

public sealed record InstructorLiveClassInput(
    Guid CourseId,
    Guid? SectionId,
    string Title,
    string? Description,
    DateTimeOffset ScheduledAtUtc,
    int DurationMinutes,
    int MaxAttendees,
    string? MeetingUrl,
    string? MeetingPassword,
    string? TimeZone = "UTC",
    string Provider = "Zoom",
    string AccessPolicy = "Enrolled",
    string? JoinInstructions = null,
    string? RecurrenceRule = null,
    int? ReminderMinutes = null,
    int? RecordingRetentionDays = null);

public sealed record LiveClassSummary(
    Guid Id,
    Guid CourseId,
    string CourseTitle,
    string Title,
    DateTimeOffset ScheduledAtUtc,
    int DurationMinutes,
    string Status,
    string Provider,
    bool IsProvisioned,
    int RegisteredCount,
    int AttendeeCount,
    int CompletedAttendeeCount,
    int RecordingCount);

public sealed record LiveClassDashboardResponse(
    int TotalScheduled,
    int Upcoming,
    int LiveNow,
    int Completed,
    int Cancelled,
    int TotalAttendanceEvents,
    int UniqueAttendees,
    double AverageAttendanceRate,
    int TotalTeachingMinutes,
    IReadOnlyCollection<LiveClassSummary> Recent);

public sealed record LiveClassAnalyticsResponse(
    Guid Id,
    string Title,
    string Status,
    int RegisteredCount,
    int AttendeeCount,
    int CompletedAttendeeCount,
    double AttendanceRate,
    int DurationMinutes,
    int AverageAttendanceSeconds,
    int RecordingCount,
    int RecordingDurationSeconds);