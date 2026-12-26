using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/gradebook")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class GradebookController(
    ApplicationDbContext dbContext,
    IGradeCalculationService gradeService,
    INotificationService? notifications = null,
    IHubContext<DashboardHub>? dashboardHub = null) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetGradebook(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(ToResponse(snapshot, canManage: true));
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetConfig(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();
        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        return Ok(snapshot.Config);
    }

    [HttpPut("config")]
    public async Task<IActionResult> UpdateConfig(Guid courseId, [FromBody] ConfigRequest request, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var config = await dbContext.CourseGradingConfigs.FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken);
        if (config is null)
        {
            config = new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId };
            dbContext.CourseGradingConfigs.Add(config);
        }
        config.PassingScorePercent = request.PassingScorePercent;
        config.GradeScale = request.GradeScale;
        config.LatePenaltyPercent = request.LatePenaltyPercent;
        config.MissingCountsAsZero = request.MissingCountsAsZero;
        config.AllowExemptions = request.AllowExemptions;
        config.AllowRetakes = request.AllowRetakes;
        config.RetakeUsesBest = request.RetakeUsesBest;
        config.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(config);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(Guid courseId, [FromBody] CategoryRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = new GradeCategory
        {
            Id = Guid.NewGuid(), CourseId = courseId, Name = request.Name.Trim(), Type = request.Type,
            Weight = request.Weight, Position = request.Position, IsActive = request.IsActive
        };
        dbContext.GradeCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetGradebook), new { courseId }, category);
    }

    [HttpPut("categories/{categoryId:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid courseId, Guid categoryId, [FromBody] CategoryRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = await dbContext.GradeCategories.FirstOrDefaultAsync(c => c.Id == categoryId && c.CourseId == courseId, cancellationToken);
        if (category is null) return NotFound();
        category.Name = request.Name.Trim();
        category.Type = request.Type;
        category.Weight = request.Weight;
        category.Position = request.Position;
        category.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(category);
    }

    [HttpDelete("categories/{categoryId:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid courseId, Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = await dbContext.GradeCategories.FirstOrDefaultAsync(c => c.Id == categoryId && c.CourseId == courseId, cancellationToken);
        if (category is null) return NotFound();
        dbContext.GradeCategories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("manual-assessments")]
    public async Task<IActionResult> CreateManualAssessment(Guid courseId, [FromBody] ManualAssessmentRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = await dbContext.GradeCategories.AnyAsync(c => c.Id == request.CategoryId && c.CourseId == courseId, cancellationToken);
        if (!category) return BadRequest(new ProblemDetails { Status = 400, Title = "Category not found for this course." });
        var assessment = new ManualAssessment
        {
            Id = Guid.NewGuid(), CourseId = courseId, CategoryId = request.CategoryId,
            Title = request.Title.Trim(), MaxMarks = request.MaxMarks, Position = request.Position
        };
        dbContext.ManualAssessments.Add(assessment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetGradebook), new { courseId }, assessment);
    }

    [HttpPut("manual-assessments/{assessmentId:guid}")]
    public async Task<IActionResult> UpdateManualAssessment(Guid courseId, Guid assessmentId, [FromBody] ManualAssessmentRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var assessment = await dbContext.ManualAssessments.FirstOrDefaultAsync(a => a.Id == assessmentId && a.CourseId == courseId, cancellationToken);
        if (assessment is null) return NotFound();
        assessment.Title = request.Title.Trim();
        assessment.MaxMarks = request.MaxMarks;
        assessment.Position = request.Position;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(assessment);
    }

    [HttpDelete("manual-assessments/{assessmentId:guid}")]
    public async Task<IActionResult> DeleteManualAssessment(Guid courseId, Guid assessmentId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var assessment = await dbContext.ManualAssessments.FirstOrDefaultAsync(a => a.Id == assessmentId && a.CourseId == courseId, cancellationToken);
        if (assessment is null) return NotFound();
        dbContext.ManualAssessments.Remove(assessment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("manual-assessments/{assessmentId:guid}/scores/{studentId:guid}")]
    public async Task<IActionResult> UpsertScore(Guid courseId, Guid assessmentId, Guid studentId, [FromBody] ScoreRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var assessment = await dbContext.ManualAssessments.FirstOrDefaultAsync(a => a.Id == assessmentId && a.CourseId == courseId, cancellationToken);
        if (assessment is null) return NotFound();

        var score = await dbContext.ManualAssessmentScores
            .FirstOrDefaultAsync(s => s.ManualAssessmentId == assessmentId && s.StudentUserId == studentId, cancellationToken);
        if (score is null)
        {
            score = new ManualAssessmentScore { Id = Guid.NewGuid(), ManualAssessmentId = assessmentId, StudentUserId = studentId };
            dbContext.ManualAssessmentScores.Add(score);
        }
        score.ObtainedMarks = request.ObtainedMarks;
        score.IsExempt = request.IsExempt;
        score.Feedback = request.Feedback;
        score.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var course = await dbContext.Courses.AsNoTracking().Select(c => c.Title).FirstOrDefaultAsync(cancellationToken);
        if (notifications is not null)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.Grading,
                $"New grade: {assessment.Title}",
                $"Your score for {assessment.Title} in {course ?? "your course"} has been posted.",
                link: $"/student/results", type: "Grading", dedupeKey: $"grade:{assessmentId}:{studentId}",
                channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        }

        // Trigger real-time dashboard update
        if (dashboardHub is not null)
        {
            await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
                "dashboardUpdated",
                new { type = "assessmentScored", courseId, studentId, assessmentId, assessmentTitle = assessment.Title, obtainedMarks = score.ObtainedMarks, isExempt = score.IsExempt, updatedAtUtc = DateTimeOffset.UtcNow },
                cancellationToken);
        }

        return Ok(score);
    }

    [HttpPost("grades/{studentId:guid}/adjust")]
    public async Task<IActionResult> AdjustGrade(Guid courseId, Guid studentId, [FromBody] AdjustRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        // Recompute first so the base is current.
        var computed = await gradeService.ComputeAndPersistAsync(courseId, studentId, cancellationToken);
        var oldPercentage = computed.FinalPercentage;
        var newPercentage = Math.Clamp(oldPercentage + request.AdjustmentPercent, 0, 100);

        computed.ManualAdjustmentPercent = request.AdjustmentPercent;
        computed.IsManuallyAdjusted = request.AdjustmentPercent != 0;
        computed.AdjustmentReason = request.Reason;
        computed.FinalPercentage = newPercentage;
        computed.LetterGrade = GradeCalculationService.LetterFor(newPercentage);
        computed.GpaPoints = GradeCalculationService.GpaFor(newPercentage);
        var config = await dbContext.CourseGradingConfigs.AsNoTracking().FirstAsync(c => c.CourseId == courseId, cancellationToken);
        computed.Passed = newPercentage >= config.PassingScorePercent;
        computed.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.GradeAdjustmentAudits.Add(new GradeAdjustmentAudit
        {
            Id = Guid.NewGuid(),
            StudentCourseGradeId = computed.Id,
            AdjustedByUserId = adminId,
            OldPercentage = oldPercentage,
            NewPercentage = newPercentage,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Manual adjustment" : request.Reason.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        var courseTitle = await dbContext.Courses.AsNoTracking().Where(c => c.Id == courseId).Select(c => c.Title).FirstOrDefaultAsync(cancellationToken);
        if (notifications is not null)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.Result,
                "Your course result was updated",
                $"Your result in {courseTitle ?? "your course"} is now {newPercentage:0.#}% ({computed.LetterGrade}).",
                link: "/student/results", type: "Result", dedupeKey: $"result:{computed.Id}",
                channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        }

        // Trigger real-time dashboard update
        if (dashboardHub is not null)
        {
            await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
                "dashboardUpdated",
                new { type = "gradeUpdated", courseId, studentId, newPercentage, letterGrade = computed.LetterGrade, passed = computed.Passed, isManuallyAdjusted = computed.IsManuallyAdjusted, updatedAtUtc = DateTimeOffset.UtcNow },
                cancellationToken);
        }

        return Ok(new { computed.Id, computed.FinalPercentage, computed.LetterGrade, computed.Passed, computed.IsManuallyAdjusted });
    }

    [HttpGet("grades/{studentId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var grade = await dbContext.StudentCourseGrades.AsNoTracking()
            .Include(g => g.AuditHistory)
            .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
        if (grade is null) return Ok(Array.Empty<object>());
        var items = grade.AuditHistory
            .OrderBy(a => a.CreatedAtUtc)
            .Select(a => new { a.Id, a.OldPercentage, a.NewPercentage, a.Reason, a.CreatedAtUtc, a.AdjustedByUserId })
            .ToList();
        return Ok(items);
    }

    [HttpPost("grades/recalculate")]
    public async Task<IActionResult> Recalculate(Guid courseId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        foreach (var student in snapshot.Students)
            await gradeService.ComputeAndPersistAsync(courseId, student.StudentUserId, cancellationToken);

        // Trigger real-time dashboard update for all students
        if (dashboardHub is not null)
        {
            foreach (var student in snapshot.Students)
            {
                await dashboardHub.Clients.Group(DashboardHub.UserGroup(student.StudentUserId)).SendAsync(
                    "dashboardUpdated",
                    new { type = "gradeRecalculated", courseId, studentId = student.StudentUserId, recalculatedAtUtc = DateTimeOffset.UtcNow },
                    cancellationToken);
            }
        }

        return Ok(new { recalculated = snapshot.Students.Count });
    }

    [HttpGet("report")]
    public async Task<IActionResult> Report(Guid courseId, [FromQuery] string format = "csv", CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        if (format != "csv")
            return Ok(ToResponse(snapshot, canManage: true));

        var sb = new StringBuilder();
        sb.AppendLine("Student,Email,FinalPercentage,LetterGrade,GpaPoints,Passed,CompletionStatus,ManuallyAdjusted");
        foreach (var row in snapshot.Students)
        {
            sb.AppendLine(string.Join(",",
                Csv(row.FirstName + " " + row.LastName),
                Csv(row.Email),
                row.FinalPercentage,
                row.LetterGrade ?? "",
                row.GpaPoints?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                row.Passed ? "Yes" : "No",
                row.CompletionStatus.ToString(),
                row.IsManuallyAdjusted ? "Yes" : "No"));
        }
        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fileName = $"gradebook-{courseId:N}.csv";
        return File(bytes, "text/csv", fileName);
    }

    [HttpGet("import-template")]
    public async Task<IActionResult> GetImportTemplate(Guid courseId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        var manualAssessments = snapshot.ManualAssessments.OrderBy(a => a.Position).ToList();

        var sb = new StringBuilder();
        // Header row: Student,Email, then each manual assessment title
        var header = new List<string> { "StudentUserId", "StudentName", "Email" };
        foreach (var a in manualAssessments)
        {
            header.Add($"Manual:{a.Id}:{a.Title}:ObtainedMarks");
            header.Add($"Manual:{a.Id}:{a.Title}:IsExempt");
            header.Add($"Manual:{a.Id}:{a.Title}:Feedback");
        }
        sb.AppendLine(string.Join(",", header.Select(Csv)));

        // Sample rows for each student
        foreach (var student in snapshot.Students)
        {
            var row = new List<string>
            {
                Csv(student.StudentUserId.ToString()),
                Csv(student.FirstName + " " + student.LastName),
                Csv(student.Email)
            };
            foreach (var a in manualAssessments)
            {
                row.Add(""); // ObtainedMarks
                row.Add("false"); // IsExempt
                row.Add(""); // Feedback
            }
            sb.AppendLine(string.Join(",", row));
        }

        var templateBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var templateFileName = $"gradebook-import-template-{courseId:N}.csv";
        return File(templateBytes, "text/csv", templateFileName);
    }

    [HttpPost("import-scores")]
    public async Task<IActionResult> ImportScores(Guid courseId, IFormFile file, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (file is null || file.Length == 0) return BadRequest("No file uploaded.");

        using var reader = new StreamReader(file.OpenReadStream());
        var headerLine = await reader.ReadLineAsync();
        if (string.IsNullOrWhiteSpace(headerLine)) return BadRequest("Empty file.");

        var headers = headerLine.Split(',').Select(h => h.Trim('"').Trim()).ToArray();
        var studentIdIndex = Array.IndexOf(headers, "StudentUserId");
        if (studentIdIndex < 0) return BadRequest("Missing StudentUserId column.");

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        var manualAssessments = snapshot.ManualAssessments.ToDictionary(a => a.Id);
        var students = snapshot.Students.ToDictionary(s => s.StudentUserId);

        var updated = 0;
        var errors = new List<string>();

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;

            var values = ParseCsvLine(line);
            if (values.Length <= studentIdIndex) continue;

            if (!Guid.TryParse(values[studentIdIndex].Trim('"').Trim(), out var studentId)) continue;
            if (!students.ContainsKey(studentId)) continue;

            for (var i = 0; i < headers.Length; i++)
            {
                var header = headers[i];
                if (!header.StartsWith("Manual:") || !header.EndsWith(":ObtainedMarks")) continue;

                var parts = header.Split(':');
                if (parts.Length < 3) continue;
                if (!Guid.TryParse(parts[1], out var assessmentId)) continue;
                if (!manualAssessments.ContainsKey(assessmentId)) continue;

                var assessment = manualAssessments[assessmentId];
                var obtainedMarksStr = i < values.Length ? values[i].Trim('"').Trim() : "";
                var isExemptStr = i + 1 < values.Length ? values[i + 1].Trim('"').Trim() : "false";
                var feedbackStr = i + 2 < values.Length ? values[i + 2].Trim('"').Trim() : "";

                var score = await dbContext.ManualAssessmentScores
                    .FirstOrDefaultAsync(s => s.ManualAssessmentId == assessmentId && s.StudentUserId == studentId, cancellationToken);

                if (score is null)
                {
                    score = new ManualAssessmentScore { Id = Guid.NewGuid(), ManualAssessmentId = assessmentId, StudentUserId = studentId };
                    dbContext.ManualAssessmentScores.Add(score);
                }

                if (bool.TryParse(isExemptStr, out var isExempt) && isExempt)
                {
                    score.IsExempt = true;
                    score.ObtainedMarks = null;
                }
                else if (decimal.TryParse(obtainedMarksStr, out var obtained) && obtained >= 0 && obtained <= assessment.MaxMarks)
                {
                    score.IsExempt = false;
                    score.ObtainedMarks = obtained;
                }
                else if (string.IsNullOrWhiteSpace(obtainedMarksStr))
                {
                    score.IsExempt = false;
                    score.ObtainedMarks = null;
                }
                else
                {
                    errors.Add($"Invalid score for student {studentId}, assessment {assessment.Title}: {obtainedMarksStr}");
                    continue;
                }

                score.Feedback = string.IsNullOrWhiteSpace(feedbackStr) ? null : feedbackStr;
                score.UpdatedAtUtc = DateTimeOffset.UtcNow;
                updated++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Recalculate grades
        foreach (var student in snapshot.Students)
            await gradeService.ComputeAndPersistAsync(courseId, student.StudentUserId, cancellationToken);

        return Ok(new { updated, errors });
    }

    private static string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        var inQuotes = false;
        var current = new StringBuilder();
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString());
        return result.ToArray();
    }

    [HttpPost("preview-weights")]
    public async Task<IActionResult> PreviewWeights(Guid courseId, [FromBody] PreviewWeightsRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        var currentCategories = snapshot.Categories.ToDictionary(c => c.Id, c => c.Weight);
        var proposedWeights = request.CategoryWeights ?? new Dictionary<Guid, decimal>();

        // Validate weights
        if (proposedWeights.Any(kvp => kvp.Value < 0 || kvp.Value > 100))
            return BadRequest("Weights must be between 0 and 100.");

        // Calculate impact
        var impactedStudents = new List<object>();
        foreach (var student in snapshot.Students)
        {
            var oldFinal = student.FinalPercentage;
            var newFinal = RecalculateWithWeights(student, snapshot.Categories, proposedWeights, snapshot.Config);
            var diff = Math.Round(newFinal - oldFinal, 2);
            if (Math.Abs(diff) > 0.01m)
            {
                impactedStudents.Add(new
                {
                    student.StudentUserId,
                    student.FirstName,
                    student.LastName,
                    student.Email,
                    OldFinalPercentage = oldFinal,
                    NewFinalPercentage = newFinal,
                    Difference = diff,
                    OldLetterGrade = student.LetterGrade,
                    NewLetterGrade = GradeCalculationService.LetterFor(newFinal),
                    OldPassed = student.Passed,
                    NewPassed = newFinal >= snapshot.Config.PassingScorePercent
                });
            }
        }

        var weightTotal = proposedWeights.Count > 0 ? proposedWeights.Values.Sum() : snapshot.Categories.Where(c => c.IsActive).Sum(c => c.Weight);
        var normalizationInfo = snapshot.WeightNormalization;

        return Ok(new
        {
            totalStudents = snapshot.Students.Count,
            impactedCount = impactedStudents.Count,
            weightTotal = Math.Round(weightTotal, 2),
            normalizationApplied = normalizationInfo?.Applied ?? false,
            impactedStudents = impactedStudents.Take(100).ToList() // Limit preview to first 100
        });
    }

    private static decimal RecalculateWithWeights(StudentGradeRow student, IReadOnlyList<GradeCategory> categories, Dictionary<Guid, decimal> proposedWeights, CourseGradingConfig config)
    {
        var weightedSum = 0m;
        var weightTotal = 0m;

        // Use proposed weights where provided, otherwise current weights
        foreach (var category in categories.Where(c => c.IsActive))
        {
            var categoryScore = student.CategoryScores.GetValueOrDefault(category.Id);
            if (categoryScore.HasValue)
            {
                var weight = proposedWeights.GetValueOrDefault(category.Id, category.Weight);
                weightedSum += categoryScore.Value * weight;
                weightTotal += weight;
            }
        }

        // Handle uncategorized
        var uncategorizedScore = student.CategoryScores.FirstOrDefault(kvp => !categories.Any(c => c.Id == kvp.Key)).Value;
        if (uncategorizedScore.HasValue)
        {
            weightedSum += uncategorizedScore.Value;
            weightTotal += 1m;
        }

        var final = weightTotal > 0 ? Math.Round(weightedSum / weightTotal, 2, MidpointRounding.AwayFromZero) : 0m;
        return Math.Clamp(final, 0, 100);
    }

    [HttpGet("grades/release-status")]
    public async Task<IActionResult> GetReleaseStatus(Guid courseId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var grades = await dbContext.StudentCourseGrades.AsNoTracking()
            .Where(g => g.CourseId == courseId)
            .Select(g => new { g.StudentUserId, g.ReleaseStatus, g.ReleasedAtUtc, g.ReleasedByUserId })
            .ToListAsync(cancellationToken);
        return Ok(grades);
    }

    [HttpPost("grades/release")]
    public async Task<IActionResult> ReleaseGrades(Guid courseId, [FromBody] ReleaseRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        var studentIds = request.StudentIds ?? new List<Guid>();
        if (studentIds.Count == 0)
        {
            // Release all pending grades for the course
            studentIds = await dbContext.StudentCourseGrades
                .Where(g => g.CourseId == courseId && g.ReleaseStatus == GradeReleaseStatus.Draft)
                .Select(g => g.StudentUserId)
                .ToListAsync(cancellationToken);
        }

        var released = 0;
        foreach (var studentId in studentIds)
        {
            var grade = await dbContext.StudentCourseGrades
                .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
            if (grade is not null && grade.ReleaseStatus != GradeReleaseStatus.Released)
            {
                grade.ReleaseStatus = GradeReleaseStatus.Released;
                grade.ReleasedAtUtc = DateTimeOffset.UtcNow;
                grade.ReleasedByUserId = adminId;
                grade.UpdatedAtUtc = DateTimeOffset.UtcNow;
                released++;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        // Notify students
        if (notifications is not null && released > 0)
        {
            var courseTitle = await dbContext.Courses.AsNoTracking().Where(c => c.Id == courseId).Select(c => c.Title).FirstOrDefaultAsync(cancellationToken);
            foreach (var studentId in studentIds)
            {
                await notifications.NotifyAsync(studentId, NotificationCategory.Result,
                    "Your course result has been released",
                    $"Your final result in {courseTitle ?? "your course"} is now available.",
                    link: "/student/results", type: "Result", dedupeKey: $"result:release:{courseId}:{studentId}",
                    channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
            }
        }

        // Trigger real-time dashboard update
        if (dashboardHub is not null && released > 0)
        {
            foreach (var studentId in studentIds)
            {
                await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
                    "dashboardUpdated",
                    new { type = "gradeReleased", courseId, studentId, releasedAtUtc = DateTimeOffset.UtcNow },
                    cancellationToken);
            }
        }

        return Ok(new { released, total = studentIds.Count });
    }

    [HttpPost("grades/pending")]
    public async Task<IActionResult> MarkPending(Guid courseId, [FromBody] ReleaseRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        var studentIds = request.StudentIds ?? new List<Guid>();
        if (studentIds.Count == 0)
        {
            studentIds = await dbContext.StudentCourseGrades
                .Where(g => g.CourseId == courseId && g.ReleaseStatus == GradeReleaseStatus.Draft)
                .Select(g => g.StudentUserId)
                .ToListAsync(cancellationToken);
        }

        var updated = 0;
        foreach (var studentId in studentIds)
        {
            var grade = await dbContext.StudentCourseGrades
                .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
            if (grade is not null && grade.ReleaseStatus == GradeReleaseStatus.Draft)
            {
                grade.ReleaseStatus = GradeReleaseStatus.PendingRelease;
                grade.UpdatedAtUtc = DateTimeOffset.UtcNow;
                updated++;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        // Trigger real-time dashboard update
        if (dashboardHub is not null && updated > 0)
        {
            foreach (var studentId in studentIds)
            {
                await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
                    "dashboardUpdated",
                    new { type = "gradeStatusChanged", courseId, studentId, status = "PendingRelease", changedAtUtc = DateTimeOffset.UtcNow },
                    cancellationToken);
            }
        }

        return Ok(new { updated, total = studentIds.Count });
    }

    [HttpPost("grades/unrelease")]
    public async Task<IActionResult> UnreleaseGrades(Guid courseId, [FromBody] ReleaseRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        var studentIds = request.StudentIds ?? new List<Guid>();
        if (studentIds.Count == 0)
        {
            studentIds = await dbContext.StudentCourseGrades
                .Where(g => g.CourseId == courseId && g.ReleaseStatus == GradeReleaseStatus.Released)
                .Select(g => g.StudentUserId)
                .ToListAsync(cancellationToken);
        }

        var updated = 0;
        foreach (var studentId in studentIds)
        {
            var grade = await dbContext.StudentCourseGrades
                .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
            if (grade is not null && grade.ReleaseStatus == GradeReleaseStatus.Released)
            {
                grade.ReleaseStatus = GradeReleaseStatus.Draft;
                grade.ReleasedAtUtc = null;
                grade.ReleasedByUserId = null;
                grade.UpdatedAtUtc = DateTimeOffset.UtcNow;
                updated++;
            }
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        // Trigger real-time dashboard update
        if (dashboardHub is not null && updated > 0)
        {
            foreach (var studentId in studentIds)
            {
                await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
                    "dashboardUpdated",
                    new { type = "gradeStatusChanged", courseId, studentId, status = "Draft", changedAtUtc = DateTimeOffset.UtcNow },
                    cancellationToken);
            }
        }

        return Ok(new { updated, total = studentIds.Count });
    }

    [HttpGet("moderation/queue")]
    [Authorize(Policy = PermissionCatalog.GradingModerate)]
    public async Task<IActionResult> GetModerationQueue(Guid courseId, [FromQuery] GradeModerationStatus? status, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        
        var query = dbContext.GradeModerations.AsNoTracking()
            .Where(m => m.CourseId == courseId);
        
        if (status.HasValue) query = query.Where(m => m.Status == status.Value);
        
        var items = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .Select(m => new
            {
                m.Id,
                m.StudentUserId,
                m.ProposedPercentage,
                m.ProposedLetterGrade,
                m.ProposedPassed,
                m.ProposedCompletionStatus,
                m.Status,
                m.ModeratorNotes,
                m.ReviewedByUserId,
                m.ReviewedAtUtc,
                m.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);
        
        return Ok(items);
    }

    [HttpPost("moderation/submit")]
    public async Task<IActionResult> SubmitForModeration(Guid courseId, [FromBody] SubmitForModerationRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        
        var studentIds = request.StudentIds ?? new List<Guid>();
        if (studentIds.Count == 0)
        {
            studentIds = await dbContext.StudentCourseGrades
                .Where(g => g.CourseId == courseId && g.ReleaseStatus == GradeReleaseStatus.Draft)
                .Select(g => g.StudentUserId)
                .ToListAsync(cancellationToken);
        }

        var ruleVersion = await dbContext.GradingRuleVersions
            .Where(v => v.CourseId == courseId)
            .OrderByDescending(v => v.Version)
            .FirstOrDefaultAsync(cancellationToken);
        
        if (ruleVersion is null) return BadRequest("No grading rule version found. Compute grades first.");

        var submitted = 0;
        foreach (var studentId in studentIds)
        {
            var grade = await dbContext.StudentCourseGrades
                .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
            if (grade is null) continue;

            var existing = await dbContext.GradeModerations
                .FirstOrDefaultAsync(m => m.CourseId == courseId && m.StudentUserId == studentId 
                    && m.Status == GradeModerationStatus.Pending, cancellationToken);
            if (existing is not null) continue;

            var moderation = new GradeModeration
            {
                Id = Guid.NewGuid(),
                CourseId = courseId,
                StudentUserId = studentId,
                GradingRuleVersionId = ruleVersion.Id,
                ProposedPercentage = grade.FinalPercentage,
                ProposedLetterGrade = grade.LetterGrade,
                ProposedGpaPoints = grade.GpaPoints,
                ProposedPassed = grade.Passed,
                ProposedCompletionStatus = grade.CompletionStatus,
                Status = GradeModerationStatus.Pending,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            dbContext.GradeModerations.Add(moderation);
            submitted++;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { submitted, total = studentIds.Count });
    }

    [HttpPost("moderation/{moderationId:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.GradingModerate)]
    public async Task<IActionResult> ApproveModeration(Guid courseId, Guid moderationId, [FromBody] ModerateRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        var moderation = await dbContext.GradeModerations
            .FirstOrDefaultAsync(m => m.Id == moderationId && m.CourseId == courseId, cancellationToken);
        if (moderation is null) return NotFound();
        if (moderation.Status != GradeModerationStatus.Pending) return BadRequest("Moderation already processed.");

        moderation.Status = GradeModerationStatus.Approved;
        moderation.ModeratorNotes = request.Notes;
        moderation.ReviewedByUserId = adminId;
        moderation.ReviewedAtUtc = DateTimeOffset.UtcNow;

        var grade = await dbContext.StudentCourseGrades
            .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == moderation.StudentUserId, cancellationToken);
        if (grade is not null)
        {
            grade.CompletionStatus = GradeCompletionStatus.Moderated;
            grade.ReleaseStatus = GradeReleaseStatus.PendingRelease;
            grade.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { moderation.Id, moderation.Status });
    }

    [HttpPost("moderation/{moderationId:guid}/reject")]
    [Authorize(Policy = PermissionCatalog.GradingModerate)]
    public async Task<IActionResult> RejectModeration(Guid courseId, Guid moderationId, [FromBody] ModerateRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        var moderation = await dbContext.GradeModerations
            .FirstOrDefaultAsync(m => m.Id == moderationId && m.CourseId == courseId, cancellationToken);
        if (moderation is null) return NotFound();
        if (moderation.Status != GradeModerationStatus.Pending) return BadRequest("Moderation already processed.");

        moderation.Status = GradeModerationStatus.Rejected;
        moderation.ModeratorNotes = request.Notes;
        moderation.ReviewedByUserId = adminId;
        moderation.ReviewedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { moderation.Id, moderation.Status });
    }

    [HttpPost("moderation/{moderationId:guid}/request-changes")]
    [Authorize(Policy = PermissionCatalog.GradingModerate)]
    public async Task<IActionResult> RequestChangesModeration(Guid courseId, Guid moderationId, [FromBody] ModerateRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        var moderation = await dbContext.GradeModerations
            .FirstOrDefaultAsync(m => m.Id == moderationId && m.CourseId == courseId, cancellationToken);
        if (moderation is null) return NotFound();
        if (moderation.Status != GradeModerationStatus.Pending) return BadRequest("Moderation already processed.");

        moderation.Status = GradeModerationStatus.RequiresChanges;
        moderation.ModeratorNotes = request.Notes;
        moderation.ReviewedByUserId = adminId;
        moderation.ReviewedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { moderation.Id, moderation.Status });
    }

    [HttpPost("preview-config")]
    public async Task<IActionResult> PreviewConfig(Guid courseId, [FromBody] PreviewConfigRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        var currentConfig = snapshot.Config;

        var proposedConfig = new CourseGradingConfig
        {
            Id = currentConfig.Id,
            CourseId = currentConfig.CourseId,
            PassingScorePercent = request.PassingScorePercent ?? currentConfig.PassingScorePercent,
            GradeScale = request.GradeScale ?? currentConfig.GradeScale,
            LatePenaltyPercent = request.LatePenaltyPercent ?? currentConfig.LatePenaltyPercent,
            MissingCountsAsZero = request.MissingCountsAsZero ?? currentConfig.MissingCountsAsZero,
            AllowExemptions = request.AllowExemptions ?? currentConfig.AllowExemptions,
            AllowRetakes = request.AllowRetakes ?? currentConfig.AllowRetakes,
            RetakeUsesBest = request.RetakeUsesBest ?? currentConfig.RetakeUsesBest
        };

        var impactedStudents = new List<object>();
        foreach (var student in snapshot.Students)
        {
            var oldFinal = student.FinalPercentage;
            var oldLetter = student.LetterGrade;
            var oldPassed = student.Passed;

            var results = student.Assessments.ToList();
            var computed = RecomputeWithConfig(results, snapshot.Categories, proposedConfig);
            var newFinal = computed.Final;
            var newLetter = computed.Letter;
            var newPassed = computed.Passed;

            var diff = Math.Round(newFinal - oldFinal, 2);
            if (Math.Abs(diff) > 0.01m || oldLetter != newLetter || oldPassed != newPassed)
            {
                impactedStudents.Add(new
                {
                    student.StudentUserId,
                    student.FirstName,
                    student.LastName,
                    student.Email,
                    OldFinalPercentage = oldFinal,
                    NewFinalPercentage = newFinal,
                    Difference = diff,
                    OldLetterGrade = oldLetter,
                    NewLetterGrade = newLetter,
                    OldPassed = oldPassed,
                    NewPassed = newPassed
                });
            }
        }

        return Ok(new
        {
            totalStudents = snapshot.Students.Count,
            impactedCount = impactedStudents.Count,
            proposedConfig = new
            {
                proposedConfig.PassingScorePercent,
                proposedConfig.GradeScale,
                proposedConfig.LatePenaltyPercent,
                proposedConfig.MissingCountsAsZero,
                proposedConfig.AllowExemptions,
                proposedConfig.AllowRetakes,
                proposedConfig.RetakeUsesBest
            },
            impactedStudents = impactedStudents.Take(100).ToList()
        });
    }

    private static GradeCalculationService.FinalResult RecomputeWithConfig(List<AssessmentResultRow> results, IReadOnlyList<GradeCategory> categories, CourseGradingConfig config)
    {
        return GradeCalculationService.ComputeFinal(results, categories.ToList(), config);
    }

    private async Task<bool> CanManageAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        return course is not null && CanManageCourse(course);
    }

    private bool CanManageCourse(Course course)
    {
        if (User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)) return true;
        if (course.InstructorUserId is not Guid instructorId) return false;
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) && instructorId == userId;
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    private static object ToResponse(GradebookSnapshot snapshot, bool canManage) => new
    {
        canManage,
        config = snapshot.Config,
        categories = snapshot.Categories,
        manualAssessments = snapshot.ManualAssessments,
        courseAverage = snapshot.CourseAverage,
        categoryAverages = snapshot.CategoryAverages,
        missingCount = snapshot.MissingCount,
        pendingCount = snapshot.PendingCount,
        weightNormalization = snapshot.WeightNormalization,
        students = snapshot.Students.Select(s => new
        {
            s.StudentUserId,
            s.FirstName,
            s.LastName,
            s.Email,
            s.FinalPercentage,
            s.LetterGrade,
            s.GpaPoints,
            s.Passed,
            completionStatus = s.CompletionStatus.ToString(),
            s.IsManuallyAdjusted,
            s.ManualAdjustmentPercent,
            categoryScores = s.CategoryScores,
            assessments = s.Assessments
        })
    };

    public sealed record ConfigRequest(
        [Range(0, 100)] int PassingScorePercent,
        GradeScale GradeScale,
        [Range(0, 100)] decimal LatePenaltyPercent,
        bool MissingCountsAsZero,
        bool AllowExemptions,
        bool AllowRetakes,
        bool RetakeUsesBest);

    public sealed record CategoryRequest(
        [Required, StringLength(120, MinimumLength = 1)] string Name,
        GradeCategoryType Type,
        [Range(0, 100)] decimal Weight,
        int Position,
        bool IsActive = true);

    public sealed record ManualAssessmentRequest(
        [Required, StringLength(180, MinimumLength = 1)] string Title,
        Guid CategoryId,
        [Range(0.01, 10000)] decimal MaxMarks,
        int Position);

    public sealed record ScoreRequest(decimal? ObtainedMarks, bool IsExempt, [StringLength(2000)] string? Feedback);

    public sealed record AdjustRequest([Range(-100, 100)] decimal AdjustmentPercent, [StringLength(1000)] string? Reason);

    public sealed record ReleaseRequest(List<Guid>? StudentIds);

    public sealed record PreviewWeightsRequest(Dictionary<Guid, decimal> CategoryWeights);

    public sealed record SubmitForModerationRequest(List<Guid>? StudentIds);

    public sealed record ModerateRequest([StringLength(2000)] string? Notes);

    public sealed record PreviewConfigRequest(
        int? PassingScorePercent,
        GradeScale? GradeScale,
        decimal? LatePenaltyPercent,
        bool? MissingCountsAsZero,
        bool? AllowExemptions,
        bool? AllowRetakes,
        bool? RetakeUsesBest);
}