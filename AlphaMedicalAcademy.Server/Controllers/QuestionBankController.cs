using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/question-bank")]
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class QuestionBankController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await dbContext.QuestionCategories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Position)
            .Select(c => new QuestionCategoryResponse(
                c.Id, c.Name, c.Description, c.IconUrl, c.Position, c.IsActive))
            .ToListAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var maxPosition = await dbContext.QuestionCategories.MaxAsync(c => (int?)c.Position) ?? 0;
        var category = new QuestionCategory
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            IconUrl = request.IconUrl,
            Position = request.Position > 0 ? request.Position : maxPosition + 1,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.QuestionCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetCategories), new { id = category.Id }, new { category.Id });
    }

    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await dbContext.QuestionCategories.SingleOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Name)) category.Name = request.Name;
        if (request.Description != null) category.Description = request.Description;
        if (request.IconUrl != null) category.IconUrl = request.IconUrl;
        if (request.Position.HasValue && request.Position.Value > 0) category.Position = request.Position.Value;
        if (request.IsActive.HasValue) category.IsActive = request.IsActive.Value;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken cancellationToken)
    {
        var category = await dbContext.QuestionCategories.SingleOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound();
        dbContext.QuestionCategories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("categories/{categoryId:guid}/topics")]
    public async Task<IActionResult> GetTopics(Guid categoryId, CancellationToken cancellationToken)
    {
        var topics = await dbContext.QuestionTopics.AsNoTracking()
            .Where(t => t.CategoryId == categoryId && t.IsActive)
            .OrderBy(t => t.Position)
            .Select(t => new QuestionTopicResponse(
                t.Id, t.CategoryId, t.Category.Name, t.Name, t.Description, t.Position, t.IsActive))
            .ToListAsync(cancellationToken);
        return Ok(topics);
    }

    [HttpPost("topics")]
    public async Task<IActionResult> CreateTopic([FromBody] CreateTopicRequest request, CancellationToken cancellationToken)
    {
        var category = await dbContext.QuestionCategories.SingleOrDefaultAsync(c => c.Id == request.CategoryId);
        if (category is null) return NotFound();

        var maxPosition = await dbContext.QuestionTopics.Where(t => t.CategoryId == request.CategoryId).MaxAsync(t => (int?)t.Position) ?? 0;
        var topic = new QuestionTopic
        {
            Id = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            Name = request.Name,
            Description = request.Description,
            Position = request.Position > 0 ? request.Position : maxPosition + 1,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.QuestionTopics.Add(topic);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetTopics), new { categoryId = request.CategoryId }, new { topic.Id });
    }

    [HttpGet("questions")]
    public async Task<IActionResult> ListQuestions(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? topicId,
        [FromQuery] QuestionType? type,
        [FromQuery] DifficultyLevel? difficulty,
        [FromQuery] bool? isApproved,
        [FromQuery] string? tag,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.QuestionBankQuestions.AsNoTracking()
            .Include(q => q.Category)
            .Include(q => q.Topic)
            .Include(q => q.Options)
            .Include(q => q.Tags)
                .ThenInclude(qt => qt.Tag)
            .AsQueryable();

        if (categoryId.HasValue) query = query.Where(q => q.CategoryId == categoryId.Value);
        if (topicId.HasValue) query = query.Where(q => q.TopicId == topicId.Value);
        if (type.HasValue) query = query.Where(q => q.Type == type.Value);
        if (difficulty.HasValue) query = query.Where(q => q.Difficulty == difficulty.Value);
        if (isApproved.HasValue) query = query.Where(q => q.IsApproved == isApproved.Value);
        if (!string.IsNullOrWhiteSpace(tag))
            query = query.Where(q => q.Tags.Any(qt => qt.Tag.Name.Contains(tag)));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(q => q.Prompt.Contains(term) || q.Explanation.Contains(term) || q.Tags.Any(qt => qt.Tag.Name.Contains(term)));
        }

        query = sort switch
        {
            "difficulty" => query.OrderBy(q => q.Difficulty).ThenByDescending(q => q.CreatedAtUtc),
            "alphabetical" => query.OrderBy(q => q.Prompt),
            "popular" => query.OrderByDescending(q => q.QuizQuestions.Count),
            _ => query.OrderByDescending(q => q.CreatedAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => MapToResponse(q))
            .ToListAsync(cancellationToken);

        return Ok(new PagedQuestionBankResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("questions/{id:guid}")]
    public async Task<IActionResult> GetQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions.AsNoTracking()
            .Include(q => q.Category)
            .Include(q => q.Topic)
            .Include(q => q.Options)
            .Include(q => q.Tags)
                .ThenInclude(qt => qt.Tag)
            .SingleOrDefaultAsync(q => q.Id == id);
        if (question is null) return NotFound();

        return Ok(MapToResponse(question));
    }

    [HttpPost("questions")]
    public async Task<IActionResult> CreateQuestion([FromBody] QuestionBankQuestionRequest request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<QuestionType>(request.Type.ToString(), true, out var type))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid question type." });
        if (!Enum.TryParse<DifficultyLevel>(request.Difficulty.ToString(), true, out var difficulty))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid difficulty level." });

        if (request.CategoryId.HasValue)
        {
            var category = await dbContext.QuestionCategories.SingleOrDefaultAsync(c => c.Id == request.CategoryId.Value);
            if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found." });
        }
        if (request.TopicId.HasValue)
        {
            var topic = await dbContext.QuestionTopics.SingleOrDefaultAsync(t => t.Id == request.TopicId.Value);
            if (topic is null) return NotFound(new ProblemDetails { Status = 404, Title = "Topic not found." });
        }

        if (request.Options == null || request.Options.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "At least one option is required." });

        var question = new QuestionBankQuestion
        {
            Id = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            TopicId = request.TopicId,
            Type = type,
            Difficulty = difficulty,
            Prompt = request.Prompt,
            Explanation = request.Explanation,
            Reference = request.Reference,
            ImageUrl = request.ImageUrl,
            Marks = request.Marks > 0 ? request.Marks : 1,
            NegativeMarks = request.NegativeMarks,
            EstimatedTimeSeconds = request.EstimatedTimeSeconds > 0 ? request.EstimatedTimeSeconds : 60,
            Version = 1,
            IsActive = true,
            IsApproved = false,
            CreatedByUserId = GetUserId() ?? Guid.Empty,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var opt in request.Options.Select((o, i) => new { o, i }))
        {
            question.Options.Add(new QuestionBankOption
            {
                Id = Guid.NewGuid(),
                QuestionId = question.Id,
                Position = opt.o.Position > 0 ? opt.o.Position : opt.i + 1,
                Text = opt.o.Text,
                IsCorrect = opt.o.IsCorrect,
                Explanation = opt.o.Explanation,
                ImageUrl = opt.o.ImageUrl,
                MatchText = opt.o.MatchText,
                OrderIndex = opt.o.OrderIndex
            });
        }

        if (request.TagIds != null && request.TagIds.Count > 0)
        {
            var tags = await dbContext.QuestionTags.Where(t => request.TagIds.Contains(t.Id)).ToListAsync(cancellationToken);
            foreach (var tag in tags)
            {
                question.Tags.Add(new QuestionBankQuestionTag { QuestionId = question.Id, TagId = tag.Id });
            }
        }

        dbContext.QuestionBankQuestions.Add(question);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetQuestion), new { id = question.Id }, new { question.Id });
    }

    [HttpPut("questions/{id:guid}")]
    public async Task<IActionResult> UpdateQuestion(Guid id, [FromBody] QuestionBankQuestionRequest request, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions
            .Include(q => q.Options)
            .Include(q => q.Tags)
            .SingleOrDefaultAsync(q => q.Id == id);
        if (question is null) return NotFound();

        if (!Enum.TryParse<QuestionType>(request.Type.ToString(), true, out var type))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid question type." });
        if (!Enum.TryParse<DifficultyLevel>(request.Difficulty.ToString(), true, out var difficulty))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid difficulty level." });

        question.Type = type;
        question.Difficulty = difficulty;
        question.Prompt = request.Prompt;
        question.Explanation = request.Explanation;
        question.Reference = request.Reference;
        question.ImageUrl = request.ImageUrl;
        question.Marks = request.Marks > 0 ? request.Marks : question.Marks;
        question.NegativeMarks = request.NegativeMarks;
        question.EstimatedTimeSeconds = request.EstimatedTimeSeconds > 0 ? request.EstimatedTimeSeconds : question.EstimatedTimeSeconds;
        question.UpdatedAtUtc = DateTimeOffset.UtcNow;

        if (request.CategoryId.HasValue)
        {
            var category = await dbContext.QuestionCategories.SingleOrDefaultAsync(c => c.Id == request.CategoryId.Value);
            if (category is null) return NotFound(new ProblemDetails { Status = 404, Title = "Category not found." });
            question.CategoryId = request.CategoryId;
        }
        if (request.TopicId.HasValue)
        {
            var topic = await dbContext.QuestionTopics.SingleOrDefaultAsync(t => t.Id == request.TopicId.Value);
            if (topic is null) return NotFound(new ProblemDetails { Status = 404, Title = "Topic not found." });
            question.TopicId = request.TopicId;
        }

        if (request.Options != null)
        {
            question.Options.Clear();
            foreach (var opt in request.Options.Select((o, i) => new { o, i }))
            {
                question.Options.Add(new QuestionBankOption
                {
                    Id = Guid.NewGuid(),
                    QuestionId = question.Id,
                    Position = opt.o.Position > 0 ? opt.o.Position : opt.i + 1,
                    Text = opt.o.Text,
                    IsCorrect = opt.o.IsCorrect,
                    Explanation = opt.o.Explanation,
                    ImageUrl = opt.o.ImageUrl,
                    MatchText = opt.o.MatchText,
                    OrderIndex = opt.o.OrderIndex
                });
            }
        }

        if (request.TagIds != null)
        {
            question.Tags.Clear();
            var tags = await dbContext.QuestionTags.Where(t => request.TagIds.Contains(t.Id)).ToListAsync(cancellationToken);
            foreach (var tag in tags)
            {
                question.Tags.Add(new QuestionBankQuestionTag { QuestionId = question.Id, TagId = tag.Id });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("questions/{id:guid}/approve")]
    public async Task<IActionResult> ApproveQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions.SingleOrDefaultAsync(q => q.Id == id);
        if (question is null) return NotFound();

        question.IsApproved = true;
        question.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("questions/{id:guid}/duplicate")]
    public async Task<IActionResult> DuplicateQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions
            .Include(q => q.Options)
            .Include(q => q.Tags)
            .SingleOrDefaultAsync(q => q.Id == id);
        if (question is null) return NotFound();

        var newQuestion = new QuestionBankQuestion
        {
            Id = Guid.NewGuid(),
            CategoryId = question.CategoryId,
            TopicId = question.TopicId,
            Type = question.Type,
            Difficulty = question.Difficulty,
            Prompt = question.Prompt,
            Explanation = question.Explanation,
            Reference = question.Reference,
            ImageUrl = question.ImageUrl,
            Marks = question.Marks,
            NegativeMarks = question.NegativeMarks,
            EstimatedTimeSeconds = question.EstimatedTimeSeconds,
            Version = 1,
            IsActive = true,
            IsApproved = false,
            CreatedByUserId = GetUserId() ?? Guid.Empty,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            PreviousVersionId = question.Id
        };

        foreach (var opt in question.Options)
        {
            newQuestion.Options.Add(new QuestionBankOption
            {
                Id = Guid.NewGuid(),
                QuestionId = newQuestion.Id,
                Position = opt.Position,
                Text = opt.Text,
                IsCorrect = opt.IsCorrect,
                Explanation = opt.Explanation,
                ImageUrl = opt.ImageUrl,
                MatchText = opt.MatchText,
                OrderIndex = opt.OrderIndex
            });
        }

        foreach (var tag in question.Tags)
        {
            newQuestion.Tags.Add(new QuestionBankQuestionTag { QuestionId = newQuestion.Id, TagId = tag.TagId });
        }

        question.Versions.Add(new QuestionBankQuestionVersion
        {
            Id = Guid.NewGuid(),
            QuestionId = question.Id,
            Version = question.Version,
            Type = question.Type,
            Prompt = question.Prompt,
            Explanation = question.Explanation,
            Reference = question.Reference,
            ImageUrl = question.ImageUrl,
            Marks = question.Marks,
            NegativeMarks = question.NegativeMarks,
            EstimatedTimeSeconds = question.EstimatedTimeSeconds,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedByUserId = GetUserId() ?? Guid.Empty
        });

        question.Version++;
        question.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.QuestionBankQuestions.Add(newQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetQuestion), new { id = newQuestion.Id }, new { newQuestion.Id });
    }

    [HttpDelete("questions/{id:guid}")]
    public async Task<IActionResult> DeleteQuestion(Guid id, CancellationToken cancellationToken)
    {
        var question = await dbContext.QuestionBankQuestions.SingleOrDefaultAsync(q => q.Id == id);
        if (question is null) return NotFound();

        if (await dbContext.QuizQuestions.AnyAsync(qq => qq.QuestionBankQuestionId == id, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "Question is used in quizzes and cannot be deleted." });

        dbContext.QuestionBankQuestions.Remove(question);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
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
    public async Task<IActionResult> CreateTag([FromBody] CreateTagRequest request, CancellationToken cancellationToken)
    {
        if (await dbContext.QuestionTags.AnyAsync(t => t.Name == request.Name, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "Tag already exists." });

        var tag = new QuestionTag
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Color = request.Color,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.QuestionTags.Add(tag);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetTags), new { id = tag.Id }, new { tag.Id });
    }

    private static QuestionBankQuestionResponse MapToResponse(QuestionBankQuestion q) =>
        new(
            q.Id,
            q.CategoryId,
            q.Category?.Name,
            q.TopicId,
            q.Topic?.Name,
            q.Type,
            q.Difficulty,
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
            q.Options.Select(o => new QuestionBankOptionResponse(
                o.Id, o.Position, o.Text, o.IsCorrect, o.Explanation, o.ImageUrl, o.MatchText, o.OrderIndex)).ToList(),
            q.Tags.Select(qt => new QuestionTagResponse(qt.Tag.Id, qt.Tag.Name, qt.Tag.Color)).ToList(),
            q.CreatedAtUtc,
            q.UpdatedAtUtc);

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}

public sealed record CreateCategoryRequest(string Name, string Description, string? IconUrl, int Position = 0);
public sealed record UpdateCategoryRequest(string? Name = null, string? Description = null, string? IconUrl = null, int? Position = null, bool? IsActive = null);
public sealed record CreateTopicRequest(Guid CategoryId, string Name, string Description, int Position = 0);
public sealed record CreateTagRequest(string Name, string? Color = null);