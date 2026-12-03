using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AlphaMedicalAcademy.Server.Services;

public sealed record AssessmentResultRow(
    Guid CategoryId,
    string SourceType,
    Guid SourceId,
    string Title,
    decimal MaxMarks,
    decimal? ObtainedMarks,
    decimal? Percentage,
    bool IsMissing,
    bool IsExempt,
    bool IsLate,
    bool IsRetake);

public sealed record StudentGradeRow(
    Guid StudentUserId,
    string FirstName,
    string LastName,
    string Email,
    IReadOnlyList<AssessmentResultRow> Assessments,
    IReadOnlyDictionary<Guid, decimal?> CategoryScores,
    decimal FinalPercentage,
    string? LetterGrade,
    decimal? GpaPoints,
    bool Passed,
    GradeCompletionStatus CompletionStatus,
    bool IsManuallyAdjusted,
    decimal ManualAdjustmentPercent);

public sealed record GradebookSnapshot(
    CourseGradingConfig Config,
    IReadOnlyList<GradeCategory> Categories,
    IReadOnlyList<ManualAssessment> ManualAssessments,
    IReadOnlyList<StudentGradeRow> Students,
    decimal CourseAverage,
    IReadOnlyDictionary<Guid, decimal?> CategoryAverages,
    int MissingCount,
    int PendingCount,
    WeightNormalizationInfo? WeightNormalization);

public sealed record WeightNormalizationInfo(
    bool Applied,
    decimal OriginalWeightTotal,
    decimal NormalizedWeightTotal,
    IReadOnlyDictionary<Guid, decimal> OriginalWeights,
    IReadOnlyDictionary<Guid, decimal> NormalizedWeights);

public interface IGradeCalculationService
{
    Task<GradebookSnapshot> BuildGradebookAsync(Guid courseId, CancellationToken cancellationToken);
    Task<StudentCourseGrade> ComputeAndPersistAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken);
}

internal sealed record QuizAttemptLite(Guid StudentUserId, Guid QuizId, int ScorePercent, int AttemptNumber);
internal sealed record ExamAttemptLite(Guid StudentUserId, Guid ExamId, int ScorePercent, int AttemptNumber);
internal sealed record AssignmentSubmissionLite(Guid StudentUserId, Guid AssignmentId, int? Score, AssignmentSubmissionStatus Status, bool IsLate, int AttemptNumber);

public sealed class GradeCalculationService(ApplicationDbContext dbContext) : IGradeCalculationService
{
    public async Task<GradebookSnapshot> BuildGradebookAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var config = await GetOrCreateConfigAsync(courseId, cancellationToken);
        var categories = await dbContext.GradeCategories.AsNoTracking()
            .Where(c => c.CourseId == courseId && c.IsActive)
            .OrderBy(c => c.Position)
            .ToListAsync(cancellationToken);
        var manualAssessments = await dbContext.ManualAssessments.AsNoTracking()
            .Where(a => a.CourseId == courseId)
            .OrderBy(a => a.Position)
            .ToListAsync(cancellationToken);

        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
            .Include(e => e.Student)
            .OrderBy(e => e.Student.LastName).ThenBy(e => e.Student.FirstName)
            .ToListAsync(cancellationToken);

        var studentIds = enrollments.Select(e => e.StudentUserId).ToList();

        var quizIds = await dbContext.Quizzes.AsNoTracking().Where(q => q.CourseId == courseId)
            .Select(q => new { q.Id, q.Title }).ToListAsync(cancellationToken);
        var quizAttemptRows = quizIds.Count > 0
            ? await dbContext.QuizAttempts.AsNoTracking()
                .Where(a => studentIds.Contains(a.StudentUserId) && quizIds.Select(q => q.Id).Contains(a.QuizId)
                    && (a.Status == QuizAttemptStatus.Graded || a.Status == QuizAttemptStatus.Submitted))
                .Select(a => new QuizAttemptLite(a.StudentUserId, a.QuizId, a.ScorePercent, a.AttemptNumber))
                .ToListAsync(cancellationToken)
            : new List<QuizAttemptLite>();

        var examIds = await dbContext.Exams.AsNoTracking().Where(e => e.CourseId == courseId)
            .Select(e => new { e.Id, e.Title }).ToListAsync(cancellationToken);
        var examAttemptRows = examIds.Count > 0
            ? await dbContext.ExamAttempts.AsNoTracking()
                .Where(a => studentIds.Contains(a.StudentUserId) && examIds.Select(e => e.Id).Contains(a.ExamId)
                    && (a.Status == ExamAttemptStatus.Graded || a.Status == ExamAttemptStatus.Submitted || a.Status == ExamAttemptStatus.AutoSubmitted))
                .Select(a => new ExamAttemptLite(a.StudentUserId, a.ExamId, a.ScorePercent, a.AttemptNumber))
                .ToListAsync(cancellationToken)
            : new List<ExamAttemptLite>();

        var assignmentIds = await dbContext.CourseAssignments.AsNoTracking().Where(a => a.CourseId == courseId)
            .Select(a => new { a.Id, a.Title, a.MaxScore }).ToListAsync(cancellationToken);
        var submissionRows = assignmentIds.Count > 0
            ? await dbContext.AssignmentSubmissions.AsNoTracking()
                .Where(s => studentIds.Contains(s.StudentUserId) && assignmentIds.Select(a => a.Id).Contains(s.AssignmentId)
                    && s.Status != AssignmentSubmissionStatus.Draft)
                .Select(s => new AssignmentSubmissionLite(s.StudentUserId, s.AssignmentId, s.Score, s.Status, s.IsLate, s.AttemptNumber))
                .ToListAsync(cancellationToken)
            : new List<AssignmentSubmissionLite>();

        var manualScores = manualAssessments.Count > 0
            ? await dbContext.ManualAssessmentScores.AsNoTracking()
                .Where(s => studentIds.Contains(s.StudentUserId) && manualAssessments.Select(a => a.Id).Contains(s.ManualAssessmentId))
                .ToDictionaryAsync(s => (s.ManualAssessmentId, s.StudentUserId), cancellationToken)
            : new Dictionary<(Guid, Guid), ManualAssessmentScore>();

        var categoryById = categories.ToDictionary(c => c.Id);
        var rows = new List<StudentGradeRow>();
        var missingCount = 0;
        var pendingCount = 0;

        pendingCount += await dbContext.AssignmentSubmissions.AsNoTracking()
            .CountAsync(s => assignmentIds.Select(a => a.Id).Contains(s.AssignmentId)
                && (s.Status == AssignmentSubmissionStatus.Submitted || s.Status == AssignmentSubmissionStatus.Late || s.Status == AssignmentSubmissionStatus.UnderReview), cancellationToken);
        if (manualAssessments.Count > 0 && studentIds.Count > 0)
        {
            var scoredPairs = manualScores.Keys.ToHashSet();
            foreach (var assessment in manualAssessments)
                foreach (var sid in studentIds)
                    if (!scoredPairs.Contains((assessment.Id, sid))) pendingCount++;
        }

        var quizCategory = GetCategoryForType(categories, GradeCategoryType.Quiz);
        var examCategory = GetCategoryForType(categories, GradeCategoryType.Exam);
        var assignmentCategory = GetCategoryForType(categories, GradeCategoryType.Assignment);

        foreach (var enrollment in enrollments)
        {
            var sid = enrollment.StudentUserId;
            var results = new List<AssessmentResultRow>();

            foreach (var quiz in quizIds)
            {
                var attempts = quizAttemptRows.Where(a => a.StudentUserId == sid && a.QuizId == quiz.Id).ToList();
                results.Add(BuildAutoResult(quizCategory, "Quiz", quiz.Id, quiz.Title, 100m,
                    attempts.ConvertAll(a => (decimal)a.ScorePercent), config.RetakeUsesBest, attempts.Count > 1));
            }
            foreach (var exam in examIds)
            {
                var attempts = examAttemptRows.Where(a => a.StudentUserId == sid && a.ExamId == exam.Id).ToList();
                results.Add(BuildAutoResult(examCategory, "Exam", exam.Id, exam.Title, 100m,
                    attempts.ConvertAll(a => (decimal)a.ScorePercent), config.RetakeUsesBest, attempts.Count > 1));
            }
            foreach (var assignment in assignmentIds)
            {
                var subs = submissionRows.Where(s => s.StudentUserId == sid && s.AssignmentId == assignment.Id)
                    .OrderByDescending(s => s.AttemptNumber).ToList();
                results.Add(BuildAssignmentResult(assignmentCategory, assignment.Id, assignment.Title, assignment.MaxScore, subs, config));
            }
            foreach (var assessment in manualAssessments)
            {
                categoryById.TryGetValue(assessment.CategoryId, out var category);
                manualScores.TryGetValue((assessment.Id, sid), out var score);
                var isExempt = score?.IsExempt == true;
                decimal? pct = null;
                if (!isExempt && score?.ObtainedMarks is decimal obtained && assessment.MaxMarks > 0)
                    pct = Math.Round(obtained / assessment.MaxMarks * 100m, 2);
                results.Add(new AssessmentResultRow(
                    category?.Id ?? Guid.Empty, "Manual", assessment.Id, assessment.Title, assessment.MaxMarks,
                    score?.ObtainedMarks, pct, IsMissing: !isExempt && score?.ObtainedMarks is null,
                    IsExempt: isExempt, IsLate: false, IsRetake: false));
            }

            var computed = ComputeFinal(results, categories, config);
            missingCount += computed.Missing;

            rows.Add(new StudentGradeRow(
                sid, enrollment.Student.FirstName, enrollment.Student.LastName, enrollment.Student.Email,
                results, computed.CategoryScores, computed.Final, computed.Letter, computed.Gpa, computed.Passed,
                computed.Completion, IsManuallyAdjusted: false, ManualAdjustmentPercent: 0));
        }

        var persisted = await dbContext.StudentCourseGrades.AsNoTracking()
            .Where(g => g.CourseId == courseId && studentIds.Contains(g.StudentUserId))
            .ToDictionaryAsync(g => g.StudentUserId, cancellationToken);
        for (var i = 0; i < rows.Count; i++)
        {
            if (persisted.TryGetValue(rows[i].StudentUserId, out var grade) && grade.IsManuallyAdjusted)
            {
                var adjusted = Math.Clamp(rows[i].FinalPercentage + grade.ManualAdjustmentPercent, 0, 100);
                rows[i] = rows[i] with
                {
                    FinalPercentage = adjusted,
                    LetterGrade = LetterFor(adjusted),
                    GpaPoints = GpaFor(adjusted),
                    Passed = adjusted >= config.PassingScorePercent,
                    IsManuallyAdjusted = true,
                    ManualAdjustmentPercent = grade.ManualAdjustmentPercent
                };
            }
        }

        var courseAverage = rows.Count > 0 ? Math.Round(rows.Average(r => r.FinalPercentage), 2) : 0m;
        var categoryAverages = categories.ToDictionary(
            c => c.Id,
            c => (decimal?)(rows.Count > 0 ? Math.Round(rows.Average(r => r.CategoryScores.GetValueOrDefault(c.Id) ?? 0m), 2) : 0m));

        // Get weight normalization from the first student's computation (all students share the same categories)
        var firstComputed = rows.Count > 0 
            ? ComputeFinal(rows[0].Assessments.ToList(), categories, config) 
            : new FinalResult(0, new Dictionary<Guid, decimal?>(), null, null, false, GradeCompletionStatus.Provisional, 0, null);

        return new GradebookSnapshot(config, categories, manualAssessments, rows, courseAverage, categoryAverages, missingCount, pendingCount, firstComputed.WeightNormalization);
    }

    public async Task<StudentCourseGrade> ComputeAndPersistAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var snapshot = await BuildGradebookAsync(courseId, cancellationToken);
        var row = snapshot.Students.FirstOrDefault(s => s.StudentUserId == studentId);
        var config = snapshot.Config;

        // Create or get grading rule version
        var ruleVersion = await GetOrCreateGradingRuleVersionAsync(courseId, config, snapshot.Categories, snapshot.ManualAssessments, "Auto-computed", cancellationToken);

        var grade = await dbContext.StudentCourseGrades
            .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
        if (grade is null)
        {
            grade = new StudentCourseGrade { Id = Guid.NewGuid(), CourseId = courseId, StudentUserId = studentId };
            dbContext.StudentCourseGrades.Add(grade);
        }

        var final = row?.FinalPercentage ?? 0m;
        if (grade.IsManuallyAdjusted) final = Math.Clamp(final + grade.ManualAdjustmentPercent, 0, 100);
        
        var oldPercentage = grade.FinalPercentage;
        grade.FinalPercentage = final;
        grade.LetterGrade = LetterFor(final);
        grade.GpaPoints = GpaFor(final);
        grade.Passed = final >= config.PassingScorePercent;
        grade.CompletionStatus = row?.CompletionStatus ?? GradeCompletionStatus.Provisional;
        grade.ComputedAtUtc = DateTimeOffset.UtcNow;
        grade.UpdatedAtUtc = DateTimeOffset.UtcNow;
        
        await dbContext.SaveChangesAsync(cancellationToken);

        // Create assessment snapshot
        await CreateAssessmentSnapshotAsync(courseId, studentId, ruleVersion.Id, row, grade, cancellationToken);

        return grade;
    }

    private async Task<GradingRuleVersion> GetOrCreateGradingRuleVersionAsync(Guid courseId, CourseGradingConfig config, 
        IReadOnlyList<GradeCategory> categories, IReadOnlyList<ManualAssessment> manualAssessments, 
        string description, CancellationToken cancellationToken)
    {
        var latest = await dbContext.GradingRuleVersions
            .Where(v => v.CourseId == courseId)
            .OrderByDescending(v => v.Version)
            .FirstOrDefaultAsync(cancellationToken);

        var configObj = new
        {
            config.Id,
            config.CourseId,
            config.PassingScorePercent,
            config.GradeScale,
            config.LatePenaltyPercent,
            config.MissingCountsAsZero,
            config.AllowExemptions,
            config.AllowRetakes,
            config.RetakeUsesBest
        };
        var categoriesObj = categories.Select(c => new { c.Id, c.Name, c.Type, c.Weight, c.Position, c.IsActive }).ToList();
        var assessmentsObj = manualAssessments.Select(a => new { a.Id, a.CategoryId, a.Title, a.MaxMarks, a.Position }).ToList();
        
        var configJson = JsonSerializer.Serialize(new { Config = configObj, Categories = categoriesObj, ManualAssessments = assessmentsObj });

        if (latest is not null && latest.ConfigJson == configJson)
        {
            return latest;
        }

        var newVersion = (latest?.Version ?? 0) + 1;
        var version = new GradingRuleVersion
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            Version = newVersion,
            ConfigJson = configJson,
            CreatedByUserId = "system",
            Description = description,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.GradingRuleVersions.Add(version);
        await dbContext.SaveChangesAsync(cancellationToken);
        return version;
    }

    private async Task CreateAssessmentSnapshotAsync(Guid courseId, Guid studentId, Guid ruleVersionId, 
        StudentGradeRow? row, StudentCourseGrade grade, CancellationToken cancellationToken)
    {
        if (row is null) return;

        var snapshotObj = new
        {
            row.StudentUserId,
            row.FirstName,
            row.LastName,
            row.Email,
            Assessments = row.Assessments,
            CategoryScores = row.CategoryScores,
            row.FinalPercentage,
            row.LetterGrade,
            row.GpaPoints,
            row.Passed,
            row.CompletionStatus,
            row.IsManuallyAdjusted,
            row.ManualAdjustmentPercent
        };

        var snapshot = new AssessmentSnapshot
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            StudentUserId = studentId,
            GradingRuleVersionId = ruleVersionId,
            SnapshotJson = JsonSerializer.Serialize(snapshotObj),
            FinalPercentage = grade.FinalPercentage,
            LetterGrade = grade.LetterGrade,
            GpaPoints = grade.GpaPoints,
            Passed = grade.Passed,
            CompletionStatus = grade.CompletionStatus,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.AssessmentSnapshots.Add(snapshot);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<CourseGradingConfig> GetOrCreateConfigAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var config = await dbContext.CourseGradingConfigs.FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken);
        if (config is null)
        {
            config = new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId };
            dbContext.CourseGradingConfigs.Add(config);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return config;
    }

    private static Guid? GetCategoryForType(List<GradeCategory> categories, GradeCategoryType type) =>
        categories.FirstOrDefault(c => c.Type == type)?.Id;

    private static AssessmentResultRow BuildAutoResult(Guid? categoryId, string sourceType, Guid sourceId, string title,
        decimal maxMarks, List<decimal> scores, bool retakeUsesBest, bool isRetake)
    {
        if (scores.Count == 0)
            return new AssessmentResultRow(categoryId ?? Guid.Empty, sourceType, sourceId, title, maxMarks, null, null, true, false, false, isRetake);
        var best = retakeUsesBest ? scores.Max() : scores[^1];
        return new AssessmentResultRow(categoryId ?? Guid.Empty, sourceType, sourceId, title, maxMarks, best, best, false, false, false, isRetake);
    }

    private static AssessmentResultRow BuildAssignmentResult(Guid? categoryId, Guid sourceId, string title, decimal maxMarks,
        List<AssignmentSubmissionLite> subs, CourseGradingConfig config)
    {
        if (subs.Count == 0)
            return new AssessmentResultRow(categoryId ?? Guid.Empty, "Assignment", sourceId, title, maxMarks, null, null, true, false, false, false);
        var chosen = config.RetakeUsesBest && subs.Count > 1
            ? subs.OrderByDescending(s => s.Score ?? 0).First()
            : subs[0];
        var score = chosen.Score;
        decimal? pct = score.HasValue && maxMarks > 0 ? Math.Round(score.Value / maxMarks * 100m, 2) : null;
        if (pct.HasValue && chosen.IsLate && config.LatePenaltyPercent > 0)
            pct = Math.Max(0, pct.Value - config.LatePenaltyPercent);
        return new AssessmentResultRow(categoryId ?? Guid.Empty, "Assignment", sourceId, title, maxMarks,
            score, pct, IsMissing: score is null, IsExempt: false, IsLate: chosen.IsLate, IsRetake: subs.Count > 1);
    }

    internal sealed record FinalResult(decimal Final, IReadOnlyDictionary<Guid, decimal?> CategoryScores, string? Letter,
        decimal? Gpa, bool Passed, GradeCompletionStatus Completion, int Missing, WeightNormalizationInfo? WeightNormalization);

    internal static FinalResult ComputeFinal(List<AssessmentResultRow> results, List<GradeCategory> categories, CourseGradingConfig config)
    {
        var categoryScores = new Dictionary<Guid, decimal?>();
        var weightedSum = 0m;
        var weightTotal = 0m;
        var missing = 0;

        // Weight normalization: if active weights don't sum to 100, normalize them proportionally
        var activeCategories = categories.Where(c => c.IsActive).ToList();
        var originalWeights = activeCategories.ToDictionary(c => c.Id, c => c.Weight);
        var originalWeightTotal = activeCategories.Sum(c => c.Weight);
        
        var normalizedWeights = new Dictionary<Guid, decimal>();
        WeightNormalizationInfo? weightNormalization = null;
        
        if (originalWeightTotal > 0 && Math.Abs(originalWeightTotal - 100m) > 0.01m)
        {
            // Normalize weights proportionally
            foreach (var cat in activeCategories)
            {
                normalizedWeights[cat.Id] = Math.Round(cat.Weight * 100m / originalWeightTotal, 2);
            }
            weightNormalization = new WeightNormalizationInfo(
                Applied: true,
                OriginalWeightTotal: originalWeightTotal,
                NormalizedWeightTotal: 100m,
                OriginalWeights: originalWeights,
                NormalizedWeights: normalizedWeights);
        }
        else
        {
            foreach (var cat in activeCategories)
            {
                normalizedWeights[cat.Id] = cat.Weight;
            }
            weightNormalization = new WeightNormalizationInfo(
                Applied: false,
                OriginalWeightTotal: originalWeightTotal,
                NormalizedWeightTotal: originalWeightTotal,
                OriginalWeights: originalWeights,
                NormalizedWeights: normalizedWeights);
        }

        foreach (var category in categories)
        {
            var items = results.Where(r => r.CategoryId == category.Id).ToList();
            if (items.Count == 0) { categoryScores[category.Id] = null; continue; }

            var nonExempt = items.Where(i => !i.IsExempt).ToList();
            missing += nonExempt.Count(i => i.IsMissing);

            decimal? categoryScore;
            if (config.MissingCountsAsZero)
            {
                categoryScore = nonExempt.Count > 0
                    ? Math.Round(nonExempt.Sum(i => i.Percentage ?? 0m) / nonExempt.Count, 2)
                    : null;
            }
            else
            {
                var scored = nonExempt.Where(i => i.Percentage.HasValue).ToList();
                categoryScore = scored.Count > 0
                    ? Math.Round(scored.Average(i => i.Percentage!.Value), 2)
                    : null;
            }

            categoryScores[category.Id] = categoryScore;
            if (categoryScore.HasValue)
            {
                var weight = normalizedWeights.GetValueOrDefault(category.Id, category.Weight);
                weightedSum += categoryScore.Value * weight;
                weightTotal += weight;
            }
        }

        var uncategorized = results.Where(r => !categories.Any(c => c.Id == r.CategoryId)).ToList();
        if (uncategorized.Count > 0)
        {
            var score = Math.Round(uncategorized.Sum(r => r.Percentage ?? 0m) / uncategorized.Count, 2);
            weightedSum += score;
            weightTotal += 1m;
        }

        var final = weightTotal > 0 ? Math.Round(weightedSum / weightTotal, 2, MidpointRounding.AwayFromZero) : 0m;
        final = Math.Clamp(final, 0, 100);
        var passed = final >= config.PassingScorePercent;
        var completion = passed ? GradeCompletionStatus.Completed
            : missing > 0 ? GradeCompletionStatus.Provisional
            : GradeCompletionStatus.Failed;
        return new FinalResult(final, categoryScores, LetterFor(final), GpaFor(final), passed, completion, missing, weightNormalization);
    }

    public static string LetterFor(decimal percentage) => percentage switch
    {
        >= 97 => "A+",
        >= 93 => "A",
        >= 90 => "A-",
        >= 87 => "B+",
        >= 83 => "B",
        >= 80 => "B-",
        >= 77 => "C+",
        >= 73 => "C",
        >= 70 => "C-",
        >= 67 => "D+",
        >= 63 => "D",
        >= 60 => "D-",
        _ => "F"
    };

    public static decimal GpaFor(decimal percentage) => percentage switch
    {
        >= 93 => 4.0m,
        >= 90 => 3.7m,
        >= 87 => 3.3m,
        >= 83 => 3.0m,
        >= 80 => 2.7m,
        >= 77 => 2.3m,
        >= 73 => 2.0m,
        >= 70 => 1.7m,
        >= 67 => 1.3m,
        >= 63 => 1.0m,
        >= 60 => 0.7m,
        _ => 0.0m
    };
}