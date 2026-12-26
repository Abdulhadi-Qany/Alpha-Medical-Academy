using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Controllers;

internal static class InstructorEnumMap
{
    public static QuestionType? ParseType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        switch (value.Trim())
        {
            case "SingleChoice": return QuestionType.SingleChoice;
            case "MultipleChoice":
            case "MultipleSelect": return QuestionType.MultipleSelect;
            case "TrueFalse": return QuestionType.TrueFalse;
            case "ShortAnswer":
                return QuestionType.ShortAnswer;
            case "Essay": return QuestionType.Essay;
            case "Numerical": return QuestionType.Numerical;
            case "MultiPart": return QuestionType.MultiPart;
            case "FillInTheBlank": return QuestionType.FillInTheBlank;
            case "Matching": return QuestionType.Matching;
            case "Ordering": return QuestionType.Ordering;
            case "ImageBased": return QuestionType.ImageBased;
            case "CaseBased": return QuestionType.CaseBased;
        }
        return Enum.TryParse<QuestionType>(value, true, out var parsed) ? parsed : (QuestionType?)null;
    }

    public static string TypeLabel(QuestionType type) => type switch
    {
        QuestionType.MultipleSelect => "MultipleChoice",
        QuestionType.Essay => "Essay",
        QuestionType.Numerical => "Numerical",
        QuestionType.MultiPart => "MultiPart",
        _ => type.ToString()
    };

    public static DifficultyLevel? ParseDifficulty(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        switch (value.Trim())
        {
            case "Easy":
            case "Beginner": return DifficultyLevel.Beginner;
            case "Medium":
            case "Intermediate": return DifficultyLevel.Intermediate;
            case "Hard":
            case "Advanced": return DifficultyLevel.Advanced;
            case "Expert": return DifficultyLevel.Expert;
        }
        return Enum.TryParse<DifficultyLevel>(value, true, out var parsed) ? parsed : (DifficultyLevel?)null;
    }

    public static string DifficultyLabel(DifficultyLevel difficulty) => difficulty switch
    {
        DifficultyLevel.Beginner => "Easy",
        DifficultyLevel.Intermediate => "Medium",
        DifficultyLevel.Advanced => "Hard",
        _ => "Expert"
    };

    public static GradingMode? ParseGradingMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        switch (value.Trim())
        {
            case "Auto":
            case "Automatic": return GradingMode.Automatic;
            case "Manual": return GradingMode.Manual;
            case "Hybrid": return GradingMode.Hybrid;
        }
        return Enum.TryParse<GradingMode>(value, true, out var parsed) ? parsed : (GradingMode?)null;
    }

    public static string GradingModeLabel(GradingMode mode) => mode switch
    {
        GradingMode.Automatic => "Auto",
        _ => mode.ToString()
    };

    public static ResultVisibility? ParseResultVisibility(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        switch (value.Trim())
        {
            case "Never":
            case "Hidden": return ResultVisibility.Hidden;
            case "Immediate":
            case "AfterSubmission": return ResultVisibility.AfterSubmission;
            case "AfterDeadline": return ResultVisibility.AfterDeadline;
            case "AfterGrading": return ResultVisibility.AfterGrading;
        }
        return Enum.TryParse<ResultVisibility>(value, true, out var parsed) ? parsed : (ResultVisibility?)null;
    }

    public static string ResultVisibilityLabel(ResultVisibility visibility) => visibility switch
    {
        ResultVisibility.Hidden => "Never",
        ResultVisibility.AfterSubmission => "AfterSubmission",
        ResultVisibility.AfterDeadline => "AfterDeadline",
        _ => "AfterGrading"
    };
}