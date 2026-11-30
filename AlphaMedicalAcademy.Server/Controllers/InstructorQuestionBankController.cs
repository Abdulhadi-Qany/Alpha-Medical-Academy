using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/question-bank")]
[Authorize]
public sealed class InstructorQuestionBankController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await dbContext.QuestionCategories.AsNoTracking()
            .OrderBy(c => c.Position).ThenBy(c => c.Name)
            .Select(c => new QuestionCategoryResponse(c.Id, c.Name, c.Description, c.IconUrl, c.Position, c.IsActive))
            .ToListAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpGet("topics")]
    public async Task<IActionResult> GetTopics([FromQuery] Guid? categoryId, CancellationToken cancellationToken)
    {
        var query = dbContext.QuestionTopics.AsNoTracking().AsQueryable();
        if (categoryId.HasValue) query = query.Where(t => t.CategoryId == categoryId.Value);
        var topics = await query.OrderBy(t => t.Position).ThenBy(t => t.Name)
            .Select(t => new QuestionTopicResponse(t.Id, t.CategoryId, t.Category.Name, t.Name, t.Description, t.Position, t.IsActive))
            .ToListAsync(cancellationToken);
        return Ok(topics);
    }

    [HttpGet("tags")]
    public async Task<IActionResult> GetTags(CancellationToken cancellationToken)
    {
        var tags = await dbContext.QuestionTags.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new QuestionTagResponse(t.Id, t.Name, t.Color))
            .ToListAsync(cancellationToken);
        return Ok(tags);
    }

    [HttpPost("tags")]
    public async Task<IActionResult> CreateTag([FromBody] InstructorTagRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Tag name is required." });
        var tag = new QuestionTag { Id = Guid.NewGuid(), Name = request.Name.Trim(), Color = request.Color };
        dbContext.QuestionTags.Add(tag);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { tag.Id });
    }

    [HttpGet("questions")]
    public async Task<IActionResult> GetQuestions(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? topicId,
        [FromQuery] string? type,
        [FromQuery] string? difficulty,
        [FromQuery] bool? isApproved,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.QuestionBankQuestions.AsNoTracking()
            .Include(q => q.Category)
            .Include(q => q.Topic)
            .Include(q => q.Options)
            .Include(q => q.Tags).ThenInclude(t => t.Tag)
            .AsQueryable();

        if (categoryId.HasValue) query = query.Where(q => q.CategoryId == categoryId.Value);
        if (topicId.HasValue) query = query.Where(q => q.TopicId == topicId.Value);
        if (isApproved.HasValue) query = query.Where(q => q.IsApproved == isApproved.Value);
        if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<QuestionType>(type, true, out var typeValue))
            query = query.Where(q => q.Type == typeValue);
        if (!string.IsNullOrWhiteSpace(difficulty) && Enum.TryParse<DifficultyLevel>(difficulty, true, out var difficultyValue))
            query = query.Where(q => q.Difficulty == difficultyValue);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(q => q.Prompt.Contains(term));
        }

        query = sort switch
        {
            "title" => query.OrderBy(q => q.Prompt),
            "oldest" => query.OrderBy(q => q.CreatedAtUtc),
            _ => query.OrderByDescending(q => q.CreatedAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(q => MapQuestion(q))
            .ToListAsync(cancellationToken);

        return Ok(new InstructorPagedQuestionsResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("questions/{id:guid}")]
    public async Task<IActionResult> GetQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions.AsNoTracking()
            .Include(q => q.Category)
            .Include(q => q.Topic)
            .Include(q => q.Options)
            .Include(q => q.Tags).ThenInclude(t => t.Tag)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound();
        return Ok(MapQuestion(question));
    }

    [HttpPost("questions")]
    public async Task<IActionResult> CreateQuestion([FromBody] InstructorQuestionRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Prompt))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Prompt is required." });
        var type = InstructorEnumMap.ParseType(request.Type);
        if (type is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid question type." });
        var difficulty = InstructorEnumMap.ParseDifficulty(request.Difficulty);
        if (difficulty is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid difficulty." });

        var question = new QuestionBankQuestion
        {
            Id = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            TopicId = request.TopicId,
            Type = type.Value,
            Difficulty = difficulty.Value,
            Prompt = request.Prompt.Trim(),
            Explanation = request.Explanation,
            Reference = request.Reference,
            ImageUrl = request.ImageUrl,
            Marks = request.Marks,
            NegativeMarks = request.NegativeMarks,
            EstimatedTimeSeconds = request.EstimatedTimeSeconds,
            IsActive = true,
            IsApproved = false,
            CreatedByUserId = userId.Value
        };
        ApplyOptions(question, request.Options);
        ApplyTags(question, request.TagIds);

        dbContext.QuestionBankQuestions.Add(question);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { question.Id });
    }

    [HttpPut("questions/{id:guid}")]
    public async Task<IActionResult> UpdateQuestion(Guid id, [FromBody] InstructorQuestionRequest request, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions
            .Include(q => q.Options)
            .Include(q => q.Tags)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound();
        var type = InstructorEnumMap.ParseType(request.Type);
        if (type is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid question type." });
        var difficulty = InstructorEnumMap.ParseDifficulty(request.Difficulty);
        if (difficulty is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid difficulty." });

        question.CategoryId = request.CategoryId;
        question.TopicId = request.TopicId;
        question.Type = type.Value;
        question.Difficulty = difficulty.Value;
        question.Prompt = request.Prompt.Trim();
        question.Explanation = request.Explanation;
        question.Reference = request.Reference;
        question.ImageUrl = request.ImageUrl;
        question.Marks = request.Marks;
        question.NegativeMarks = request.NegativeMarks;
        question.EstimatedTimeSeconds = request.EstimatedTimeSeconds;
        question.Version += 1;
        question.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.QuestionBankOptions.RemoveRange(question.Options);
        question.Options.Clear();
        ApplyOptions(question, request.Options);

        foreach (var existingTag in question.Tags.ToList())
            dbContext.Remove(existingTag);
        question.Tags.Clear();
        ApplyTags(question, request.TagIds);

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("questions/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound();
        question.IsApproved = true;
        question.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("questions/{id:guid}/duplicate")]
    public async Task<IActionResult> Duplicate(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var source = await dbContext.QuestionBankQuestions.AsNoTracking()
            .Include(q => q.Options)
            .Include(q => q.Tags)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (source is null) return NotFound();

        var copy = new QuestionBankQuestion
        {
            Id = Guid.NewGuid(),
            CategoryId = source.CategoryId,
            TopicId = source.TopicId,
            Type = source.Type,
            Difficulty = source.Difficulty,
            Prompt = source.Prompt,
            Explanation = source.Explanation,
            Reference = source.Reference,
            ImageUrl = source.ImageUrl,
            Marks = source.Marks,
            NegativeMarks = source.NegativeMarks,
            EstimatedTimeSeconds = source.EstimatedTimeSeconds,
            IsActive = true,
            IsApproved = false,
            CreatedByUserId = userId.Value
        };
        foreach (var option in source.Options)
            copy.Options.Add(new QuestionBankOption
            {
                Id = Guid.NewGuid(),
                Position = option.Position,
                Text = option.Text,
                IsCorrect = option.IsCorrect,
                Explanation = option.Explanation,
                ImageUrl = option.ImageUrl,
                MatchText = option.MatchText,
                OrderIndex = option.OrderIndex
            });
        foreach (var tag in source.Tags)
            copy.Tags.Add(new QuestionBankQuestionTag { QuestionId = copy.Id, TagId = tag.TagId });

        dbContext.QuestionBankQuestions.Add(copy);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { copy.Id });
    }

    [HttpDelete("questions/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null) return NotFound();
        dbContext.QuestionBankQuestions.Remove(question);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static InstructorQuestionResponse MapQuestion(QuestionBankQuestion q) => new(
        q.Id,
        q.CategoryId,
        q.Category != null ? q.Category.Name : null,
        q.TopicId,
        q.Topic != null ? q.Topic.Name : null,
        InstructorEnumMap.TypeLabel(q.Type),
        InstructorEnumMap.DifficultyLabel(q.Difficulty),
        q.Prompt,
        q.Explanation,
        q.Reference,
        q.ImageUrl,
        q.Marks,
        q.NegativeMarks,
        q.EstimatedTimeSeconds,
        q.Version,
        q.IsActive,
        q.IsApproved,
        q.Options.OrderBy(o => o.Position)
            .Select(o => new QuestionBankOptionResponse(o.Id, o.Position, o.Text, o.IsCorrect, o.Explanation, o.ImageUrl, o.MatchText, o.OrderIndex))
            .ToList(),
        q.Tags.Select(t => new QuestionTagResponse(t.Tag.Id, t.Tag.Name, t.Tag.Color)).ToList(),
        q.CreatedAtUtc,
        q.UpdatedAtUtc);

    private void ApplyOptions(QuestionBankQuestion question, IReadOnlyCollection<InstructorOptionRequest>? options)
    {
        if (options is null) return;
        var position = 1;
        foreach (var option in options)
        {
            question.Options.Add(new QuestionBankOption
            {
                Id = Guid.NewGuid(),
                QuestionId = question.Id,
                Position = option.Position > 0 ? option.Position : position,
                Text = option.Text,
                IsCorrect = option.IsCorrect,
                Explanation = option.Explanation,
                ImageUrl = option.ImageUrl,
                MatchText = option.MatchText,
                OrderIndex = option.OrderIndex
            });
            position++;
        }
    }

    private void ApplyTags(QuestionBankQuestion question, IReadOnlyCollection<Guid>? tagIds)
    {
        if (tagIds is null) return;
        foreach (var tagId in tagIds.Distinct())
            question.Tags.Add(new QuestionBankQuestionTag { QuestionId = question.Id, TagId = tagId });
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}

public sealed record InstructorTagRequest(string Name, string? Color);

public sealed record InstructorOptionRequest(
    int Position,
    string Text,
    bool IsCorrect,
    string? Explanation,
    string? ImageUrl,
    string? MatchText,
    int? OrderIndex);

public sealed record InstructorQuestionRequest(
    Guid? CategoryId,
    Guid? TopicId,
    string Type,
    string Difficulty,
    string Prompt,
    string? Explanation,
    string? Reference,
    string? ImageUrl,
    decimal Marks,
    decimal? NegativeMarks,
    int EstimatedTimeSeconds,
    IReadOnlyCollection<InstructorOptionRequest> Options,
    IReadOnlyCollection<Guid> TagIds);

public sealed record InstructorQuestionResponse(
    Guid Id,
    Guid? CategoryId,
    string? CategoryName,
    Guid? TopicId,
    string? TopicName,
    string Type,
    string Difficulty,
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

public sealed record InstructorPagedQuestionsResponse(
    IReadOnlyCollection<InstructorQuestionResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);