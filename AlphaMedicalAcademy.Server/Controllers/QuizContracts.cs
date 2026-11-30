using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Controllers;

public sealed record QuizRequest(
    string Title,
    string Description,
    string Instructions,
    Guid CourseId,
    Guid? SectionId,
    Guid? LessonId,
    int PassingScorePercent,
    int MaximumAttempts,
    int? TimeLimitMinutes,
    bool RandomizeQuestions,
    bool RandomizeAnswers,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    string ResultVisibility,
    string GradingMode,
    bool AllowPartialMarks,
    bool AllowNegativeMarking,
    decimal NegativeMarkPenaltyPercent,
    bool RequireAllQuestions,
    bool ShowCorrectAnswers,
    bool ShowExplanations);

public sealed record QuizResponse(
    Guid Id,
    string Title,
    string Description,
    string Instructions,
    Guid CourseId,
    string CourseTitle,
    Guid? SectionId,
    string? SectionTitle,
    Guid? LessonId,
    string? LessonTitle,
    int PassingScorePercent,
    int MaximumAttempts,
    int? TimeLimitMinutes,
    bool RandomizeQuestions,
    bool RandomizeAnswers,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    string ResultVisibility,
    string GradingMode,
    bool AllowPartialMarks,
    bool AllowNegativeMarking,
    decimal NegativeMarkPenaltyPercent,
    bool RequireAllQuestions,
    bool ShowCorrectAnswers,
    bool ShowExplanations,
    int QuestionCount,
    IReadOnlyList<QuizQuestionResponse> Questions,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    string CreatedByName);

public sealed record PagedQuizResponse(
    IReadOnlyCollection<QuizResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record QuizQuestionRequest(
    Guid QuestionBankQuestionId,
    int Position,
    decimal Marks,
    decimal? NegativeMarks);

public sealed record QuizQuestionResponse(
    Guid Id,
    int Position,
    decimal Marks,
    decimal? NegativeMarks,
    Guid QuestionBankQuestionId,
    string QuestionPrompt,
    QuestionType QuestionType,
    DifficultyLevel Difficulty,
    IReadOnlyCollection<QuestionBankOptionResponse> Options);

public sealed record QuestionBankOptionResponse(
    Guid Id,
    int Position,
    string Text,
    bool IsCorrect,
    string? Explanation,
    string? ImageUrl,
    string? MatchText,
    int? OrderIndex);

public sealed record QuestionBankQuestionRequest(
    Guid? CategoryId,
    Guid? TopicId,
    QuestionType Type,
    DifficultyLevel Difficulty,
    string Prompt,
    string? Explanation,
    string? Reference,
    string? ImageUrl,
    decimal Marks,
    decimal? NegativeMarks,
    int EstimatedTimeSeconds,
    IReadOnlyCollection<QuestionBankOptionRequest> Options,
    IReadOnlyCollection<Guid> TagIds);

public sealed record QuestionBankOptionRequest(
    int Position,
    string Text,
    bool IsCorrect,
    string? Explanation,
    string? ImageUrl,
    string? MatchText,
    int? OrderIndex);

public sealed record QuestionBankQuestionResponse(
    Guid Id,
    Guid? CategoryId,
    string? CategoryName,
    Guid? TopicId,
    string? TopicName,
    QuestionType Type,
    DifficultyLevel Difficulty,
    string Prompt,
    string? Explanation,
    string? Reference,
    string? ImageUrl,
    decimal Marks,
    decimal? NegativeMarks,
    int EstimatedTimeSeconds,
    int Version,
    bool IsActive,
    bool IsApproved,
    IReadOnlyCollection<QuestionBankOptionResponse> Options,
    IReadOnlyCollection<QuestionTagResponse> Tags,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record QuestionCategoryResponse(
    Guid Id,
    string Name,
    string Description,
    string? IconUrl,
    int Position,
    bool IsActive);

public sealed record QuestionTopicResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string Description,
    int Position,
    bool IsActive);

public sealed record QuestionTagResponse(
    Guid Id,
    string Name,
    string? Color);

public sealed record PagedQuestionBankResponse(
    IReadOnlyCollection<QuestionBankQuestionResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record QuizAttemptStartResponse(
    Guid AttemptId,
    Guid QuizId,
    string QuizTitle,
    int TimeLimitMinutes,
    int TotalQuestions,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    IReadOnlyCollection<QuizDeliveryQuestionResponse> Questions);

public sealed record QuizDeliveryQuestionResponse(
    Guid QuizQuestionId,
    int Position,
    QuestionType Type,
    string Prompt,
    decimal Marks,
    IReadOnlyCollection<QuizDeliveryOptionResponse> Options,
    bool IsMarkedForReview);

public sealed record QuizDeliveryOptionResponse(
    Guid Id,
    int Position,
    string Text,
    string? ImageUrl,
    string? MatchText,
    int? OrderIndex);

public sealed record SubmitQuizAnswerRequest(
    Guid QuizQuestionId,
    IReadOnlyCollection<Guid> SelectedOptionIds,
    string? TextAnswer,
    string? TextResponse,
    string? MatchingPairsJson,
    string? OrderingJson,
    string? CaseResponseJson,
    bool MarkedForReview);

public sealed record SubmitQuizRequest(
    IReadOnlyCollection<SubmitQuizAnswerRequest> Answers);

public sealed record QuizResultResponse(
    Guid AttemptId,
    int ScorePercent,
    bool Passed,
    decimal TotalMarksObtained,
    decimal TotalMarksAvailable,
    DateTimeOffset SubmittedAtUtc,
    int TimeSpentSeconds,
    IReadOnlyCollection<QuizAnswerResultResponse> Answers);

public sealed record QuizAnswerResultResponse(
    Guid QuizQuestionId,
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

public sealed record QuizAttemptHistoryResponse(
    Guid Id,
    Guid QuizId,
    string QuizTitle,
    int AttemptNumber,
    QuizAttemptStatus Status,
    int ScorePercent,
    bool Passed,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset? GradedAtUtc,
    int TimeSpentSeconds);