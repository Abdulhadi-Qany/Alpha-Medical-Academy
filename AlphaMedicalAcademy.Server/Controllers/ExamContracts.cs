using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Controllers;

public sealed record ExamRequest(
    Guid CourseId,
    Guid? SectionId,
    Guid? LessonId,
    string Title,
    string Description,
    string Instructions,
    int PassingScorePercent,
    int MaximumAttempts,
    int TimeLimitMinutes,
    bool RandomizeQuestions,
    bool RandomizeAnswers,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    string ResultVisibility,
    bool AllowPartialMarks,
    bool AllowNegativeMarking,
    decimal NegativeMarkPenaltyPercent,
    bool RequireAllQuestions,
    bool ShowCorrectAnswers,
    bool ShowExplanations,
    bool EnableProctoring,
    string? ProctoringProvider,
    string? ProctoringConfigJson,
    bool RequireFullScreen,
    bool PreventCopyPaste,
    bool PreventRightClick,
    int MaxTabSwitches,
    string? Status);

public sealed record ExamResponse(
    Guid Id,
    Guid CourseId,
    string CourseTitle,
    Guid? SectionId,
    string? SectionTitle,
    Guid? LessonId,
    string? LessonTitle,
    string Title,
    string Description,
    string Instructions,
    int PassingScorePercent,
    int MaximumAttempts,
    int TimeLimitMinutes,
    bool RandomizeQuestions,
    bool RandomizeAnswers,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    string ResultVisibility,
    bool AllowPartialMarks,
    bool AllowNegativeMarking,
    decimal NegativeMarkPenaltyPercent,
    bool RequireAllQuestions,
    bool ShowCorrectAnswers,
    bool ShowExplanations,
    bool EnableProctoring,
    string? ProctoringProvider,
    string? ProctoringConfigJson,
    bool RequireFullScreen,
    bool PreventCopyPaste,
    bool PreventRightClick,
    int MaxTabSwitches,
    string Status,
    int QuestionCount,
    IReadOnlyList<ExamQuestionResponse> Questions,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string CreatedByName);

public sealed record PagedExamResponse(
    IReadOnlyCollection<ExamResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record ExamQuestionRequest(
    Guid QuestionBankQuestionId,
    int Position,
    decimal Marks,
    decimal? NegativeMarks);

public sealed record ExamQuestionResponse(
    Guid Id,
    int Position,
    decimal Marks,
    decimal? NegativeMarks,
    Guid QuestionBankQuestionId,
    string QuestionPrompt,
    QuestionType QuestionType,
    DifficultyLevel Difficulty,
    IReadOnlyCollection<QuestionBankOptionResponse> Options);

public sealed record UpdateExamQuestionMarksRequest(decimal? Marks = null, decimal? NegativeMarks = null);

public sealed record ExamInfoResponse(
    Guid ExamId,
    string Title,
    string Description,
    string Instructions,
    int TimeLimitMinutes,
    int TotalQuestions,
    decimal TotalMarks,
    int MaximumAttempts,
    int AttemptsUsed,
    bool EnableProctoring,
    bool RequireFullScreen,
    bool PreventCopyPaste,
    bool PreventRightClick,
    int MaxTabSwitches,
    DateTimeOffset AvailableFromUtc,
    DateTimeOffset AvailableUntilUtc);

public sealed record ExamAttemptStartResponse(
    Guid AttemptId,
    Guid ExamId,
    string ExamTitle,
    int TimeLimitMinutes,
    int TotalQuestions,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    IReadOnlyCollection<ExamDeliveryQuestionResponse> Questions);

public sealed record ExamDeliveryQuestionResponse(
    Guid ExamQuestionId,
    int Position,
    QuestionType Type,
    string Prompt,
    decimal Marks,
    IReadOnlyCollection<QuizDeliveryOptionResponse> Options,
    bool IsMarkedForReview);

public sealed record SubmitExamAnswerRequest(
    Guid ExamQuestionId,
    IReadOnlyCollection<Guid> SelectedOptionIds,
    string? TextAnswer,
    string? TextResponse,
    string? MatchingPairsJson,
    string? OrderingJson,
    string? CaseResponseJson,
    bool MarkedForReview);

public sealed record SubmitExamRequest(
    IReadOnlyCollection<SubmitExamAnswerRequest> Answers);

public sealed record ExamResultResponse(
    Guid AttemptId,
    int ScorePercent,
    bool Passed,
    decimal TotalMarksObtained,
    decimal TotalMarksAvailable,
    DateTimeOffset SubmittedAtUtc,
    int TimeSpentSeconds,
    IReadOnlyCollection<ExamAnswerResultResponse> Answers);

public sealed record ExamAnswerResultResponse(
    Guid ExamQuestionId,
    int Position,
    QuestionType Type,
    string Prompt,
    IReadOnlyCollection<Guid> SelectedOptionIds,
    IReadOnlyCollection<Guid> CorrectOptionIds,
    string? TextAnswer,
    string? TextResponse,
    string? MatchingPairsJson,
    string? OrderingJson,
    string? CaseResponseJson,
    bool IsCorrect,
    decimal MarksObtained,
    decimal? NegativeMarksApplied,
    string? Explanation,
    string? GradingNotes);

public sealed record ExamAttemptHistoryResponse(
    Guid Id,
    Guid ExamId,
    string ExamTitle,
    int AttemptNumber,
    ExamAttemptStatus Status,
    int ScorePercent,
    bool Passed,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset? GradedAtUtc,
    int TimeSpentSeconds);

public sealed record GradeExamRequest(
    string? GradingNotes,
    IReadOnlyCollection<GradeAnswerRequest>? Answers);

public sealed record GradeAnswerRequest(
    Guid ExamAnswerId,
    decimal MarksObtained,
    string? GradingNotes);