using System.Net;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.ContentManagement;

public sealed class ExternalLinkValidationOptions
{
    public TimeSpan CheckInterval { get; init; } = TimeSpan.FromHours(24);
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);
    public int MaxRedirects { get; init; } = 5;
    public bool ValidateOnSave { get; init; } = true;
    public string[] AllowedSchemes { get; init; } = ["http", "https"];
    public string UserAgent { get; init; } = "AlphaMedicalAcademy/1.0 LinkValidator";
}

public interface IExternalLinkValidationService
{
    Task<ExternalLinkValidationResult> ValidateUrlAsync(string url, CancellationToken cancellationToken = default);
    Task ValidateLessonLinksAsync(Guid lessonId, CancellationToken cancellationToken = default);
    Task ValidateAllLessonsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExternalLinkValidation>> GetInvalidLinksAsync(CancellationToken cancellationToken = default);
}

public sealed record ExternalLinkValidationResult(
    bool IsValid,
    int? StatusCode,
    string? ErrorMessage,
    string? FinalUrl,
    int RedirectCount,
    TimeSpan ResponseTime);

public sealed class ExternalLinkValidationService : BackgroundService, IExternalLinkValidationService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<ExternalLinkValidationOptions> _options;
    private readonly ILogger<ExternalLinkValidationService> _logger;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public ExternalLinkValidationService(
        IServiceProvider serviceProvider,
        IHttpClientFactory httpClientFactory,
        IOptions<ExternalLinkValidationOptions> options,
        ILogger<ExternalLinkValidationService> logger)
    {
        _serviceProvider = serviceProvider;
        _httpClientFactory = httpClientFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("External link validation service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ValidateAllLessonsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during scheduled link validation");
            }

            await Task.Delay(_options.Value.CheckInterval, stoppingToken);
        }
    }

    public async Task<ExternalLinkValidationResult> ValidateUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
            return new ExternalLinkValidationResult(false, null, "URL is empty", null, 0, TimeSpan.Zero);

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            !_options.Value.AllowedSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase))
        {
            return new ExternalLinkValidationResult(false, null, "Invalid URL scheme", null, 0, TimeSpan.Zero);
        }

        var client = _httpClientFactory.CreateClient("LinkValidator");
        client.Timeout = _options.Value.Timeout;
        client.DefaultRequestHeaders.UserAgent.ParseAdd(_options.Value.UserAgent);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        int redirectCount = 0;
        string? finalUrl = url;
        string? errorMessage = null;
        int? statusCode = null;

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Head, url);
            request.Headers.Add("Accept", "*/*");

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            stopwatch.Stop();

            statusCode = (int)response.StatusCode;
            finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? url;

            var isSuccess = response.IsSuccessStatusCode ||
                           response.StatusCode == HttpStatusCode.NotModified ||
                           response.StatusCode == HttpStatusCode.MethodNotAllowed; // Some servers don't support HEAD

            // If HEAD fails with MethodNotAllowed, try GET
            if (response.StatusCode == HttpStatusCode.MethodNotAllowed)
            {
                using var getResponse = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                statusCode = (int)getResponse.StatusCode;
                finalUrl = getResponse.RequestMessage?.RequestUri?.ToString() ?? url;
                isSuccess = getResponse.IsSuccessStatusCode;
            }

            redirectCount = GetRedirectCount(response);

            return new ExternalLinkValidationResult(isSuccess, statusCode, errorMessage, finalUrl, redirectCount, stopwatch.Elapsed);
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            errorMessage = ex.Message;
            _logger.LogWarning(ex, "HTTP request failed for URL: {Url}", url);
            return new ExternalLinkValidationResult(false, null, errorMessage, finalUrl, redirectCount, stopwatch.Elapsed);
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            stopwatch.Stop();
            errorMessage = "Request timeout";
            _logger.LogWarning("Timeout validating URL: {Url}", url);
            return new ExternalLinkValidationResult(false, null, errorMessage, finalUrl, redirectCount, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            errorMessage = ex.Message;
            _logger.LogError(ex, "Unexpected error validating URL: {Url}", url);
            return new ExternalLinkValidationResult(false, null, errorMessage, finalUrl, redirectCount, stopwatch.Elapsed);
        }
    }

    public async Task ValidateLessonLinksAsync(Guid lessonId, CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var lesson = await dbContext.CourseLessons
                .Include(l => l.EducationalResources)
                .Include(l => l.MedicalSources)
                .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);

            if (lesson is null)
            {
                _logger.LogWarning("Lesson {LessonId} not found for link validation", lessonId);
                return;
            }

            var urlsToCheck = new List<(string Url, string SourceType, Guid SourceId)>();

            // Check educational resources with external URLs
            foreach (var resource in lesson.EducationalResources.Where(r => !string.IsNullOrEmpty(r.ExternalUrl)))
            {
                urlsToCheck.Add((resource.ExternalUrl!, "EducationalResource", resource.Id));
            }

            // Check medical content sources
            foreach (var source in lesson.MedicalSources.Where(s => !string.IsNullOrEmpty(s.SourceUrl)))
            {
                urlsToCheck.Add((source.SourceUrl!, "MedicalContentSource", source.Id));
            }

            // Check lesson external URL
            if (!string.IsNullOrEmpty(lesson.ExternalUrl))
            {
                urlsToCheck.Add((lesson.ExternalUrl!, "CourseLesson", lesson.Id));
            }

            // Check content HTML for links (basic extraction)
            if (!string.IsNullOrEmpty(lesson.Content))
            {
                var extractedUrls = ExtractUrlsFromHtml(lesson.Content);
                foreach (var extractedUrl in extractedUrls)
                {
                    urlsToCheck.Add((extractedUrl, "LessonContent", lesson.Id));
                }
            }

            foreach (var (url, sourceType, sourceId) in urlsToCheck)
            {
                var result = await ValidateUrlAsync(url, cancellationToken);

                var validation = new ExternalLinkValidation
                {
                    Id = Guid.NewGuid(),
                    LessonId = lessonId,
                    Url = url,
                    IsValid = result.IsValid,
                    StatusCode = result.StatusCode,
                    ErrorMessage = result.ErrorMessage,
                    CheckedAtUtc = DateTimeOffset.UtcNow,
                    RedirectCount = result.RedirectCount,
                    FinalUrl = result.FinalUrl
                };

                dbContext.ExternalLinkValidations.Add(validation);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Validated {Count} links for lesson {LessonId}", urlsToCheck.Count, lessonId);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task ValidateAllLessonsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting validation of all lesson links");

        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var lessonIds = await dbContext.CourseLessons
            .Where(l => l.ExternalUrl != null ||
                       l.Content != null ||
                       l.EducationalResources.Any(r => r.ExternalUrl != null) ||
                       l.MedicalSources.Any(s => s.SourceUrl != null))
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Found {Count} lessons with external links to validate", lessonIds.Count);

        foreach (var lessonId in lessonIds)
        {
            if (cancellationToken.IsCancellationRequested) break;
            await ValidateLessonLinksAsync(lessonId, cancellationToken);
        }

        _logger.LogInformation("Completed validation of all lesson links");
    }

    public async Task<IReadOnlyList<ExternalLinkValidation>> GetInvalidLinksAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return await dbContext.ExternalLinkValidations
            .AsNoTracking()
            .Where(v => !v.IsValid)
            .OrderByDescending(v => v.CheckedAtUtc)
            .Take(500)
            .ToListAsync(cancellationToken);
    }

    private static int GetRedirectCount(HttpResponseMessage response)
    {
        // This is a simplified approach; in reality, you'd need to track redirects manually
        // or use a custom HttpMessageHandler to count redirects
        return 0;
    }

    private static List<string> ExtractUrlsFromHtml(string html)
    {
        var urls = new List<string>();
        if (string.IsNullOrWhiteSpace(html)) return urls;

        // Simple regex to extract href and src attributes
        var hrefMatches = System.Text.RegularExpressions.Regex.Matches(html, @"href\s*=\s*[""']([^""']+)[""']", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (System.Text.RegularExpressions.Match match in hrefMatches)
        {
            if (match.Groups[1].Success)
                urls.Add(match.Groups[1].Value);
        }

        var srcMatches = System.Text.RegularExpressions.Regex.Matches(html, @"src\s*=\s*[""']([^""']+)[""']", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (System.Text.RegularExpressions.Match match in srcMatches)
        {
            if (match.Groups[1].Success)
                urls.Add(match.Groups[1].Value);
        }

        return urls.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}

public static class ExternalLinkValidationServiceExtensions
{
    public static IServiceCollection AddExternalLinkValidation(this IServiceCollection services, Action<ExternalLinkValidationOptions>? configure = null)
    {
        if (configure != null)
        {
            services.Configure(configure);
        }

        services.AddHttpClient("LinkValidator", client =>
        {
            client.DefaultRequestHeaders.Add("Accept", "*/*");
        });

        services.AddHostedService<ExternalLinkValidationService>();
        services.AddScoped<IExternalLinkValidationService>(sp => sp.GetRequiredService<ExternalLinkValidationService>());

        return services;
    }
}