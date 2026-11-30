using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class GradeCalculationServiceTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static Guid AddCourse(ApplicationDbContext db, Guid? instructorUserId = null)
    {
        var id = Guid.NewGuid();
        db.Courses.Add(new Course { Id = id, Title = "Test Course", InstructorUserId = instructorUserId });
        return id;
    }

    private static Guid AddStudent(ApplicationDbContext db, string first, string last)
    {
        var id = Guid.NewGuid();
        db.Users.Add(new ApplicationUser
        {
            Id = id,
            FirstName = first,
            LastName = last,
            Email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}@test.com",
            UserName = $"{first}{last}",
            EmailConfirmed = true
        });
        return id;
    }

    private static void Enroll(ApplicationDbContext db, Guid courseId, Guid studentId)
        => db.Enrollments.Add(new Enrollment
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            StudentUserId = studentId,
            Status = EnrollmentStatus.Active
        });

    private static Guid AddCategory(ApplicationDbContext db, Guid courseId, GradeCategoryType type, decimal weight, int position = 0)
    {
        var id = Guid.NewGuid();
        db.GradeCategories.Add(new GradeCategory
        {
            Id = id,
            CourseId = courseId,
            Name = type.ToString(),
            Type = type,
            Weight = weight,
            Position = position
        });
        return id;
    }

    private static Guid AddQuiz(ApplicationDbContext db, Guid courseId, string title)
    {
        var id = Guid.NewGuid();
        db.Quizzes.Add(new Quiz { Id = id, CourseId = courseId, Title = title });
        return id;
    }

    private static void AddQuizAttempt(ApplicationDbContext db, Guid quizId, Guid studentId, int score, int attemptNumber)
        => db.QuizAttempts.Add(new QuizAttempt
        {
            Id = Guid.NewGuid(),
            QuizId = quizId,
            StudentUserId = studentId,
            Status = QuizAttemptStatus.Graded,
            ScorePercent = score,
            AttemptNumber = attemptNumber
        });

    private static Guid AddExam(ApplicationDbContext db, Guid courseId, string title)
    {
        var id = Guid.NewGuid();
        db.Exams.Add(new Exam { Id = id, CourseId = courseId, Title = title });
        return id;
    }

    private static void AddExamAttempt(ApplicationDbContext db, Guid examId, Guid studentId, int score, int attemptNumber)
        => db.ExamAttempts.Add(new ExamAttempt
        {
            Id = Guid.NewGuid(),
            ExamId = examId,
            StudentUserId = studentId,
            Status = ExamAttemptStatus.Graded,
            ScorePercent = score,
            AttemptNumber = attemptNumber
        });

    private static Guid AddAssignment(ApplicationDbContext db, Guid courseId, string title, int maxScore)
    {
        var id = Guid.NewGuid();
        db.CourseAssignments.Add(new CourseAssignment { Id = id, CourseId = courseId, Title = title, MaxScore = maxScore });
        return id;
    }

    private static void AddSubmission(ApplicationDbContext db, Guid assignmentId, Guid studentId, int? score, bool isLate, int attemptNumber)
        => db.AssignmentSubmissions.Add(new AssignmentSubmission
        {
            Id = Guid.NewGuid(),
            AssignmentId = assignmentId,
            StudentUserId = studentId,
            Status = isLate ? AssignmentSubmissionStatus.Late : AssignmentSubmissionStatus.Submitted,
            Score = score,
            IsLate = isLate,
            AttemptNumber = attemptNumber
        });

    private static Guid AddManualAssessment(ApplicationDbContext db, Guid courseId, Guid categoryId, string title, decimal maxMarks)
    {
        var id = Guid.NewGuid();
        db.ManualAssessments.Add(new ManualAssessment
        {
            Id = id,
            CourseId = courseId,
            CategoryId = categoryId,
            Title = title,
            MaxMarks = maxMarks
        });
        return id;
    }

    private static void AddManualScore(ApplicationDbContext db, Guid assessmentId, Guid studentId, decimal? obtained, bool isExempt = false)
        => db.ManualAssessmentScores.Add(new ManualAssessmentScore
        {
            Id = Guid.NewGuid(),
            ManualAssessmentId = assessmentId,
            StudentUserId = studentId,
            ObtainedMarks = obtained,
            IsExempt = isExempt
        });

    private static async Task<GradebookSnapshot> BuildAsync(ApplicationDbContext db, Guid courseId)
    {
        await db.SaveChangesAsync();
        var service = new GradeCalculationService(db);
        return await service.BuildGradebookAsync(courseId, CancellationToken.None);
    }

    [TestMethod]
    public async Task WeightedAverage_CombinesCategoryScoresByWeight()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Ada", "Lovelace");
        Enroll(db, courseId, studentId);
        AddCategory(db, courseId, GradeCategoryType.Quiz, 50, 0);
        AddCategory(db, courseId, GradeCategoryType.Exam, 50, 1);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 80, 1);
        var examId = AddExam(db, courseId, "Exam 1");
        AddExamAttempt(db, examId, studentId, 90, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(85.00m, row.FinalPercentage);
        Assert.AreEqual("B", row.LetterGrade);
        Assert.AreEqual(3.0m, row.GpaPoints);
        Assert.IsTrue(row.Passed);
        Assert.AreEqual(GradeCompletionStatus.Completed, row.CompletionStatus);
    }

    [TestMethod]
    public async Task PercentageResult_RoundsToTwoDecimals()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Alan", "Turing");
        Enroll(db, courseId, studentId);
        var categoryId = AddCategory(db, courseId, GradeCategoryType.Custom, 100);
        var assessmentId = AddManualAssessment(db, courseId, categoryId, "Practical", 3m);
        AddManualScore(db, assessmentId, studentId, 1m);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(33.33m, row.FinalPercentage);
    }

    [TestMethod]
    public async Task AssignmentPercentage_RoundsToTwoDecimals()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Grace", "Hopper");
        Enroll(db, courseId, studentId);
        AddCategory(db, courseId, GradeCategoryType.Assignment, 100);
        var assignmentId = AddAssignment(db, courseId, "Essay", 7);
        AddSubmission(db, assignmentId, studentId, 5, false, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(71.43m, row.FinalPercentage);
    }

    [TestMethod]
    public async Task MissingAssessment_CountsAsZero_WhenConfigured()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Edsger", "Dijkstra");
        Enroll(db, courseId, studentId);
        AddCategory(db, courseId, GradeCategoryType.Quiz, 50, 0);
        AddCategory(db, courseId, GradeCategoryType.Exam, 50, 1);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        var examId = AddExam(db, courseId, "Exam 1");
        AddExamAttempt(db, examId, studentId, 80, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(40.00m, row.FinalPercentage);
        Assert.AreEqual(1, snapshot.MissingCount);
    }

    [TestMethod]
    public async Task MissingAssessment_Excluded_WhenConfigured()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Edsger", "Dijkstra");
        Enroll(db, courseId, studentId);
        db.CourseGradingConfigs.Add(new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId, MissingCountsAsZero = false });
        AddCategory(db, courseId, GradeCategoryType.Quiz, 50, 0);
        AddCategory(db, courseId, GradeCategoryType.Exam, 50, 1);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        var examId = AddExam(db, courseId, "Exam 1");
        AddExamAttempt(db, examId, studentId, 80, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(80.00m, row.FinalPercentage);
        Assert.AreEqual(1, snapshot.MissingCount);
    }

    [TestMethod]
    public async Task ExemptAssessment_IsExcludedFromCategoryAverage()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Barbara", "Liskov");
        Enroll(db, courseId, studentId);
        var categoryId = AddCategory(db, courseId, GradeCategoryType.Quiz, 50);
        var manualId = AddManualAssessment(db, courseId, categoryId, "Participation", 100m);
        AddManualScore(db, manualId, studentId, null, isExempt: true);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 90, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();
        var category = snapshot.Categories.Single();

        Assert.AreEqual(90.00m, row.CategoryScores[category.Id]!.Value);
        Assert.AreEqual(90.00m, row.FinalPercentage);
        Assert.IsTrue(row.Assessments.Single(a => a.SourceType == "Manual").IsExempt);
    }

    [TestMethod]
    public async Task LateSubmission_AppliesConfiguredPenalty()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Ken", "Thompson");
        Enroll(db, courseId, studentId);
        db.CourseGradingConfigs.Add(new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId, LatePenaltyPercent = 10m });
        AddCategory(db, courseId, GradeCategoryType.Assignment, 100);
        var assignmentId = AddAssignment(db, courseId, "Essay", 100);
        AddSubmission(db, assignmentId, studentId, 80, true, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(70.00m, row.FinalPercentage);
        Assert.IsTrue(row.Assessments.Single().IsLate);
    }

    [TestMethod]
    public async Task Retake_UsesBestAttempt_WhenConfigured()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Dennis", "Ritchie");
        Enroll(db, courseId, studentId);
        AddCategory(db, courseId, GradeCategoryType.Quiz, 100);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 90, 1);
        AddQuizAttempt(db, quizId, studentId, 60, 2);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(90.00m, row.FinalPercentage);
    }

    [TestMethod]
    public async Task Retake_UsesLatestAttempt_WhenConfigured()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Dennis", "Ritchie");
        Enroll(db, courseId, studentId);
        db.CourseGradingConfigs.Add(new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId, RetakeUsesBest = false });
        AddCategory(db, courseId, GradeCategoryType.Quiz, 100);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 90, 1);
        AddQuizAttempt(db, quizId, studentId, 60, 2);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(60.00m, row.FinalPercentage);
    }

    [TestMethod]
    public async Task ManualOverride_IsAppliedOnTopOfComputedGrade()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Margaret", "Hamilton");
        Enroll(db, courseId, studentId);
        AddCategory(db, courseId, GradeCategoryType.Quiz, 100);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 80, 1);
        db.StudentCourseGrades.Add(new StudentCourseGrade
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            StudentUserId = studentId,
            IsManuallyAdjusted = true,
            ManualAdjustmentPercent = 5m
        });

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(85.00m, row.FinalPercentage);
        Assert.IsTrue(row.IsManuallyAdjusted);
        Assert.AreEqual(5m, row.ManualAdjustmentPercent);
        Assert.AreEqual("B", row.LetterGrade);
    }

    [TestMethod]
    public async Task PassingThreshold_DrivesPassAndCompletion()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Donald", "Knuth");
        Enroll(db, courseId, studentId);
        db.CourseGradingConfigs.Add(new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId, PassingScorePercent = 60 });
        AddCategory(db, courseId, GradeCategoryType.Quiz, 100);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 55, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.IsFalse(row.Passed);
        Assert.AreEqual(GradeCompletionStatus.Failed, row.CompletionStatus);
    }

    [TestMethod]
    public async Task PassingThreshold_MarksCompleted_WhenMet()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Donald", "Knuth");
        Enroll(db, courseId, studentId);
        db.CourseGradingConfigs.Add(new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId, PassingScorePercent = 60 });
        AddCategory(db, courseId, GradeCategoryType.Quiz, 100);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 60, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.IsTrue(row.Passed);
        Assert.AreEqual(GradeCompletionStatus.Completed, row.CompletionStatus);
    }

    [TestMethod]
    public void LetterAndGpaBoundaries_AreCorrect()
    {
        Assert.AreEqual("A+", GradeCalculationService.LetterFor(97m));
        Assert.AreEqual("A", GradeCalculationService.LetterFor(93m));
        Assert.AreEqual("B+", GradeCalculationService.LetterFor(87m));
        Assert.AreEqual("B", GradeCalculationService.LetterFor(83m));
        Assert.AreEqual("F", GradeCalculationService.LetterFor(59.99m));

        Assert.AreEqual(4.0m, GradeCalculationService.GpaFor(93m));
        Assert.AreEqual(3.0m, GradeCalculationService.GpaFor(83m));
        Assert.AreEqual(0.0m, GradeCalculationService.GpaFor(59m));
    }

    [TestMethod]
    public async Task UncategorizedAssessment_CountsAsWeightOne()
    {
        using var db = NewContext();
        var courseId = AddCourse(db);
        var studentId = AddStudent(db, "Niklaus", "Wirth");
        Enroll(db, courseId, studentId);
        var quizId = AddQuiz(db, courseId, "Quiz 1");
        AddQuizAttempt(db, quizId, studentId, 75, 1);

        var snapshot = await BuildAsync(db, courseId);
        var row = snapshot.Students.Single();

        Assert.AreEqual(75.00m, row.FinalPercentage);
    }
}