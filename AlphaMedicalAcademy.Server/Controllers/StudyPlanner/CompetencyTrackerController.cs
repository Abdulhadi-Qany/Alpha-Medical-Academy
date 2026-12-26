using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers.StudyPlanner;

[ApiController]
[Route("api/v1/student/competencies")]
[Authorize]
public sealed class CompetencyTrackerController(ApplicationDbContext dbContext, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("frameworks")]
    public async Task<IActionResult> GetFrameworks(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var frameworks = await dbContext.CompetencyFrameworks.AsNoTracking()
            .Where(f => f.IsActive)
            .Select(f => new CompetencyFrameworkResponse(
                f.Id,
                f.Name,
                f.Description,
                f.Version,
                f.Competencies.Count))
            .ToListAsync(cancellationToken);

        return Ok(frameworks);
    }

    [HttpGet("frameworks/{id:guid}")]
    public async Task<IActionResult> GetFramework(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var framework = await dbContext.CompetencyFrameworks.AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new CompetencyFrameworkDetailResponse(
                f.Id,
                f.Name,
                f.Description,
                f.Version,
                f.IsActive,
                f.CreatedAtUtc,
                f.UpdatedAtUtc,
                f.Competencies.Select(c => new CompetencyResponse(
                    c.Id,
                    c.Code,
                    c.Title,
                    c.Description,
                    c.Domain.ToString(),
                    c.Order,
                    c.IsRequired,
                    c.MinAssessmentsRequired,
                    c.ParentCompetencyId,
                    c.SubCompetencies.Select(sc => new CompetencyResponse(
                        sc.Id,
                        sc.Code,
                        sc.Title,
                        sc.Description,
                        sc.Domain.ToString(),
                        sc.Order,
                        sc.IsRequired,
                        sc.MinAssessmentsRequired,
                        sc.ParentCompetencyId,
                        new List<CompetencyResponse>())).ToList())).ToList(),
                f.Competencies.Count))
            .FirstOrDefaultAsync(cancellationToken);

        if (framework is null) return NotFound();
        return Ok(framework);
    }

    [HttpGet("progress")]
    public async Task<IActionResult> GetProgress(
        [FromQuery] Guid? frameworkId,
        [FromQuery] CompetencyDomain? domain,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var query = dbContext.StudentCompetencyProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId);

        if (frameworkId.HasValue)
            query = query.Where(p => p.Competency.FrameworkId == frameworkId.Value);

        if (domain.HasValue)
            query = query.Where(p => p.Competency.Domain == domain.Value);

        var progress = await query
            .OrderBy(p => p.Competency.Domain)
            .ThenBy(p => p.Competency.Order)
            .Select(p => new StudentCompetencyProgressResponse(
                p.Id,
                p.CompetencyId,
                p.Competency.Code,
                p.Competency.Title,
                p.Competency.Domain.ToString(),
                p.CurrentLevel.ToString(),
                p.OverallScore,
                p.AssessmentsCompleted,
                p.AssessmentsRequired,
                p.LastAssessedAtUtc,
                p.AchievedAtUtc,
                p.IsAchieved))
            .ToListAsync(cancellationToken);

        return Ok(progress);
    }

    [HttpGet("progress/{competencyId:guid}")]
    public async Task<IActionResult> GetCompetencyProgress(Guid competencyId, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var progress = await dbContext.StudentCompetencyProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId && p.CompetencyId == competencyId)
            .Include(p => p.Competency)
                .ThenInclude(c => c.Assessments)
            .Include(p => p.Assessments)
                .ThenInclude(a => a.Assessment)
            .Select(p => new StudentCompetencyDetailResponse(
                p.Id,
                p.CompetencyId,
                p.Competency.Code,
                p.Competency.Title,
                p.Competency.Domain.ToString(),
                p.CurrentLevel.ToString(),
                p.OverallScore,
                p.AssessmentsCompleted,
                p.AssessmentsRequired,
                p.LastAssessedAtUtc,
                p.AchievedAtUtc,
                p.IsAchieved,
                p.Assessments.Select(a => new StudentCompetencyAssessmentResponse(
                    a.Id,
                    a.AssessmentId,
                    a.Assessment.Title,
                    a.Assessment.Method.ToString(),
                    a.Assessment.ExpectedLevel.ToString(),
                    a.AssessedLevel.ToString(),
                    a.Score,
                    a.Feedback,
                    a.Evidence,
                    a.AssessedAtUtc,
                    a.AssessedByUserId)).ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (progress is null)
        {
            // Return default progress if none exists
            var competency = await dbContext.Competencies.AsNoTracking()
                .Where(c => c.Id == competencyId)
                .Select(c => new { c.Id, c.Code, c.Title, c.Domain, c.MinAssessmentsRequired })
                .FirstOrDefaultAsync(cancellationToken);

            if (competency is null) return NotFound();

            return Ok(new StudentCompetencyDetailResponse(
                Guid.Empty,
                competency.Id,
                competency.Code,
                competency.Title,
                competency.Domain.ToString(),
                CompetencyLevel.Novice.ToString(),
                0,
                0,
                competency.MinAssessmentsRequired,
                null,
                null,
                false,
                new List<StudentCompetencyAssessmentResponse>()));
        }

        return Ok(progress);
    }

    [HttpGet("assessments/{competencyId:guid}")]
    public async Task<IActionResult> GetAssessments(Guid competencyId, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var assessments = await dbContext.CompetencyAssessments.AsNoTracking()
            .Where(a => a.CompetencyId == competencyId)
            .OrderBy(a => a.IsFormative ? 0 : 1)
            .ThenBy(a => a.Title)
            .Select(a => new CompetencyAssessmentResponse(
                a.Id,
                a.CompetencyId,
                a.Title,
                a.Description,
                a.Method.ToString(),
                a.ExpectedLevel.ToString(),
                a.Weight,
                a.IsFormative,
                a.AvailableFromUtc,
                a.AvailableToUtc))
            .ToListAsync(cancellationToken);

        return Ok(assessments);
    }

    [HttpPost("assessments/{competencyId:guid}/submit")]
    [Authorize(Roles = "Instructor,Administrator,SuperAdministrator,AcademicManager")]
    public async Task<IActionResult> SubmitAssessment(
        Guid competencyId,
        [FromBody] SubmitAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var assessorId)) return Unauthorized();

        if (!Enum.TryParse<CompetencyLevel>(request.AssessedLevel, true, out var level))
            return BadRequest(new { error = "Invalid competency level." });

        if (request.Score < 0 || request.Score > 100)
            return BadRequest(new { error = "Score must be between 0 and 100." });

        var competency = await dbContext.Competencies.FirstOrDefaultAsync(c => c.Id == competencyId, cancellationToken);
        if (competency is null) return NotFound();

        var studentId = request.StudentUserId;
        if (studentId == Guid.Empty) return BadRequest(new { error = "Student ID is required." });

        var assessment = await dbContext.CompetencyAssessments.FirstOrDefaultAsync(a => a.Id == request.AssessmentId, cancellationToken);
        if (assessment is null) return NotFound(new { error = "Assessment not found." });

        // Get or create progress record
        var progress = await dbContext.StudentCompetencyProgress.FirstOrDefaultAsync(
            p => p.StudentUserId == studentId && p.CompetencyId == competencyId, cancellationToken);

        if (progress is null)
        {
            progress = new StudentCompetencyProgress
            {
                StudentUserId = studentId,
                CompetencyId = competencyId,
                CurrentLevel = CompetencyLevel.Novice,
                AssessmentsRequired = competency.MinAssessmentsRequired
            };
            dbContext.StudentCompetencyProgress.Add(progress);
        }

        // Create assessment record
        var studentAssessment = new StudentCompetencyAssessment
        {
            StudentUserId = studentId,
            CompetencyId = competencyId,
            AssessmentId = request.AssessmentId,
            AssessedByUserId = assessorId,
            AssessedLevel = level,
            Score = request.Score,
            Feedback = request.Feedback?.Trim() ?? "",
            Evidence = request.Evidence?.Trim() ?? "",
            AssessedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.StudentCompetencyAssessments.Add(studentAssessment);

        // Update progress
        var allAssessments = await dbContext.StudentCompetencyAssessments
            .Where(a => a.StudentUserId == studentId && a.CompetencyId == competencyId)
            .ToListAsync(cancellationToken);

        progress.AssessmentsCompleted = allAssessments.Count + 1;
        progress.LastAssessedAtUtc = DateTimeOffset.UtcNow;

        if (allAssessments.Count > 0)
        {
            progress.OverallScore = (allAssessments.Average(a => a.Score) * allAssessments.Count + request.Score) / (allAssessments.Count + 1);
        }
        else
        {
            progress.OverallScore = request.Score;
        }

        // Determine current level based on average score
        progress.CurrentLevel = progress.OverallScore switch
        {
            >= 90 => CompetencyLevel.Expert,
            >= 80 => CompetencyLevel.Proficient,
            >= 70 => CompetencyLevel.Competent,
            >= 60 => CompetencyLevel.AdvancedBeginner,
            _ => CompetencyLevel.Novice
        };

        if (progress.IsAchieved && progress.AchievedAtUtc is null)
        {
            progress.AchievedAtUtc = DateTimeOffset.UtcNow;
        }

        progress.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Assessment submitted successfully.", progressId = progress.Id });
    }

    [HttpGet("milestones")]
    public async Task<IActionResult> GetMilestones(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var milestones = await dbContext.CompetencyMilestones.AsNoTracking()
            .Where(m => m.StudentUserId == studentId)
            .OrderBy(m => m.TargetDateUtc)
            .Select(m => new CompetencyMilestoneResponse(
                m.Id,
                m.Title,
                m.Description,
                m.Domain.ToString(),
                m.TargetLevel.ToString(),
                m.TargetDateUtc,
                m.AchievedAtUtc,
                m.IsCompleted))
            .ToListAsync(cancellationToken);

        return Ok(milestones);
    }

    [HttpPost("milestones")]
    public async Task<IActionResult> CreateMilestone([FromBody] CreateMilestoneRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new { error = "Title is required." });
        if (!Enum.TryParse<CompetencyDomain>(request.Domain, true, out var domain)) return BadRequest(new { error = "Invalid domain." });
        if (!Enum.TryParse<CompetencyLevel>(request.TargetLevel, true, out var level)) return BadRequest(new { error = "Invalid target level." });

        var milestone = new CompetencyMilestone
        {
            StudentUserId = studentId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? "",
            Domain = domain,
            TargetLevel = level,
            TargetDateUtc = request.TargetDateUtc
        };

        dbContext.CompetencyMilestones.Add(milestone);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetMilestones), new { id = milestone.Id }, new CompetencyMilestoneResponse(
            milestone.Id,
            milestone.Title,
            milestone.Description,
            milestone.Domain.ToString(),
            milestone.TargetLevel.ToString(),
            milestone.TargetDateUtc,
            milestone.AchievedAtUtc,
            milestone.IsCompleted));
    }

    [HttpPut("milestones/{id:guid}")]
    public async Task<IActionResult> UpdateMilestone(Guid id, [FromBody] UpdateMilestoneRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var milestone = await dbContext.CompetencyMilestones.FirstOrDefaultAsync(m => m.Id == id && m.StudentUserId == studentId, cancellationToken);
        if (milestone is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Title))
            milestone.Title = request.Title.Trim();

        if (request.Description != null)
            milestone.Description = request.Description.Trim();

        if (!string.IsNullOrWhiteSpace(request.Domain) && Enum.TryParse<CompetencyDomain>(request.Domain, true, out var domain))
            milestone.Domain = domain;

        if (!string.IsNullOrWhiteSpace(request.TargetLevel) && Enum.TryParse<CompetencyLevel>(request.TargetLevel, true, out var level))
            milestone.TargetLevel = level;

        if (request.TargetDateUtc.HasValue)
            milestone.TargetDateUtc = request.TargetDateUtc.Value;

        if (request.AchievedAtUtc.HasValue)
            milestone.AchievedAtUtc = request.AchievedAtUtc.Value;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new CompetencyMilestoneResponse(
            milestone.Id,
            milestone.Title,
            milestone.Description,
            milestone.Domain.ToString(),
            milestone.TargetLevel.ToString(),
            milestone.TargetDateUtc,
            milestone.AchievedAtUtc,
            milestone.IsCompleted));
    }

    [HttpDelete("milestones/{id:guid}")]
    public async Task<IActionResult> DeleteMilestone(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var milestone = await dbContext.CompetencyMilestones.FirstOrDefaultAsync(m => m.Id == id && m.StudentUserId == studentId, cancellationToken);
        if (milestone is null) return NotFound();

        dbContext.CompetencyMilestones.Remove(milestone);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(
        [FromQuery] Guid? frameworkId,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var query = dbContext.StudentCompetencyProgress.AsNoTracking()
            .Where(p => p.StudentUserId == studentId);

        if (frameworkId.HasValue)
            query = query.Where(p => p.Competency.FrameworkId == frameworkId.Value);

        var progress = await query.ToListAsync(cancellationToken);

        var totalCompetencies = await dbContext.Competencies
            .Where(c => !frameworkId.HasValue || c.FrameworkId == frameworkId.Value)
            .CountAsync(cancellationToken);

        var stats = new
        {
            totalCompetencies,
            trackedCompetencies = progress.Count,
            achieved = progress.Count(p => p.IsAchieved),
            inProgress = progress.Count(p => p.AssessmentsCompleted > 0 && !p.IsAchieved),
            notStarted = progress.Count(p => p.AssessmentsCompleted == 0),
            byDomain = progress
                .GroupBy(p => p.Competency.Domain.ToString())
                .ToDictionary(g => g.Key, g => new
                {
                    total = g.Count(),
                    achieved = g.Count(p => p.IsAchieved),
                    averageScore = g.Average(p => p.OverallScore)
                }),
            byLevel = progress
                .GroupBy(p => p.CurrentLevel.ToString())
                .ToDictionary(g => g.Key, g => g.Count()),
            averageScore = progress.Count > 0 ? progress.Average(p => p.OverallScore) : 0
        };

        return Ok(stats);
    }
}

public sealed record CompetencyFrameworkResponse(
    Guid Id,
    string Name,
    string Description,
    string Version,
    int CompetencyCount);

public sealed record CompetencyFrameworkDetailResponse(
    Guid Id,
    string Name,
    string Description,
    string Version,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<CompetencyResponse> Competencies,
    int CompetencyCount);

public sealed record CompetencyResponse(
    Guid Id,
    string Code,
    string Title,
    string Description,
    string Domain,
    int Order,
    bool IsRequired,
    int MinAssessmentsRequired,
    Guid? ParentCompetencyId,
    IReadOnlyList<CompetencyResponse> SubCompetencies);

public sealed record StudentCompetencyProgressResponse(
    Guid Id,
    Guid CompetencyId,
    string Code,
    string Title,
    string Domain,
    string CurrentLevel,
    double OverallScore,
    int AssessmentsCompleted,
    int AssessmentsRequired,
    DateTimeOffset? LastAssessedAtUtc,
    DateTimeOffset? AchievedAtUtc,
    bool IsAchieved);

public sealed record StudentCompetencyDetailResponse(
    Guid Id,
    Guid CompetencyId,
    string Code,
    string Title,
    string Domain,
    string CurrentLevel,
    double OverallScore,
    int AssessmentsCompleted,
    int AssessmentsRequired,
    DateTimeOffset? LastAssessedAtUtc,
    DateTimeOffset? AchievedAtUtc,
    bool IsAchieved,
    IReadOnlyList<StudentCompetencyAssessmentResponse> Assessments);

public sealed record StudentCompetencyAssessmentResponse(
    Guid Id,
    Guid AssessmentId,
    string AssessmentTitle,
    string AssessmentMethod,
    string ExpectedLevel,
    string AssessedLevel,
    double Score,
    string Feedback,
    string Evidence,
    DateTimeOffset AssessedAtUtc,
    Guid AssessedByUserId);

public sealed record CompetencyAssessmentResponse(
    Guid Id,
    Guid CompetencyId,
    string Title,
    string Description,
    string Method,
    string ExpectedLevel,
    int Weight,
    bool IsFormative,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableToUtc);

public sealed record SubmitAssessmentRequest(
    Guid StudentUserId,
    Guid AssessmentId,
    string AssessedLevel,
    double Score,
    string? Feedback,
    string? Evidence);

public sealed record CompetencyMilestoneResponse(
    Guid Id,
    string Title,
    string Description,
    string Domain,
    string TargetLevel,
    DateTimeOffset TargetDateUtc,
    DateTimeOffset? AchievedAtUtc,
    bool IsCompleted);

public sealed record CreateMilestoneRequest(
    string Title,
    string? Description,
    string Domain,
    string TargetLevel,
    DateTimeOffset TargetDateUtc);

public sealed record UpdateMilestoneRequest(
    string? Title,
    string? Description,
    string? Domain,
    string? TargetLevel,
    DateTimeOffset? TargetDateUtc,
    DateTimeOffset? AchievedAtUtc);