using AlphaMedicalAcademy.Server.Services.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.BackgroundJobs;

/// <summary>
/// Background service that periodically scans storage for orphaned files
/// (files in storage that have no corresponding EducationalResource records)
/// and optionally cleans them up.
/// </summary>
public class OrphanCleanupBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrphanCleanupBackgroundService> _logger;
    private readonly IStorageProvider _storageProvider;
    private readonly OrphanCleanupOptions _options;

    public OrphanCleanupBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<OrphanCleanupBackgroundService> logger,
        IStorageProvider storageProvider,
        IOptions<OrphanCleanupOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _storageProvider = storageProvider;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Orphan cleanup background service is disabled.");
            return;
        }

        _logger.LogInformation("Orphan cleanup background service started. Interval: {Interval}", _options.CleanupInterval);

        // Initial delay before first run
        await Task.Delay(_options.InitialDelay, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunCleanupAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during orphan cleanup execution");
            }

            // Wait for next interval
            try
            {
                await Task.Delay(_options.CleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Orphan cleanup background service stopped.");
    }

    private async Task RunCleanupAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting orphan cleanup scan...");

        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AlphaMedicalAcademy.Server.Data.ApplicationDbContext>();

        // Get all file paths referenced in EducationalResource records
        var referencedPaths = await dbContext.EducationalResources
            .Where(r => !string.IsNullOrEmpty(r.FilePath))
            .Select(r => r.FilePath!)
            .Distinct()
            .ToListAsync(cancellationToken);

        var referencedPathSet = new HashSet<string>(referencedPaths, StringComparer.OrdinalIgnoreCase);

        _logger.LogInformation("Found {Count} referenced file paths in database", referencedPathSet.Count);

        // Scan storage for all files
        var orphanedFiles = new List<OrphanedFileInfo>();
        var totalFilesScanned = 0;

        await foreach (var fileInfo in _storageProvider.ListFilesAsync("", cancellationToken))
        {
            totalFilesScanned++;
            cancellationToken.ThrowIfCancellationRequested();

            if (_options.ExcludedPaths.Any(excluded =>
                    fileInfo.Path.StartsWith(excluded.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (fileInfo.LastModifiedUtc > DateTimeOffset.UtcNow.Subtract(_options.MinimumOrphanAge))
            {
                continue;
            }

            if (!referencedPathSet.Contains(fileInfo.Path) && orphanedFiles.Count < _options.MaxFilesPerRun)
            {
                orphanedFiles.Add(new OrphanedFileInfo
                {
                    Path = fileInfo.Path,
                    SizeBytes = fileInfo.SizeBytes,
                    LastModifiedUtc = fileInfo.LastModifiedUtc,
                    ContentType = fileInfo.ContentType
                });
            }
        }

        _logger.LogInformation("Scanned {TotalFiles} files in storage. Found {OrphanCount} orphaned files.", totalFilesScanned, orphanedFiles.Count);

        if (orphanedFiles.Count == 0)
        {
            _logger.LogInformation("No orphaned files found.");
            return;
        }

        // Log orphaned files
        foreach (var orphan in orphanedFiles)
        {
            _logger.LogWarning("Orphaned file found: {Path} ({Size} bytes, LastModified: {LastModified})",
                orphan.Path, orphan.SizeBytes, orphan.LastModifiedUtc);
        }

        // Optionally delete orphaned files
        if (_options.AutoDeleteOrphans)
        {
            _logger.LogInformation("Auto-delete enabled. Deleting {Count} orphaned files...", orphanedFiles.Count);

            var deletedCount = 0;
            var failedCount = 0;

            foreach (var orphan in orphanedFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    await _storageProvider.DeleteAsync(orphan.Path, cancellationToken);
                    deletedCount++;
                    _logger.LogInformation("Deleted orphaned file: {Path}", orphan.Path);
                }
                catch (Exception ex)
                {
                    failedCount++;
                    _logger.LogError(ex, "Failed to delete orphaned file: {Path}", orphan.Path);
                }
            }

            _logger.LogInformation("Orphan cleanup completed. Deleted: {Deleted}, Failed: {Failed}", deletedCount, failedCount);
        }
        else
        {
            _logger.LogInformation("Auto-delete disabled. Orphaned files reported but not deleted. Enable AutoDeleteOrphans in configuration to automatically remove them.");
        }
    }
}

/// <summary>
/// Configuration options for the orphan cleanup background service
/// </summary>
public class OrphanCleanupOptions
{
    public const string SectionName = "OrphanCleanup";

    /// <summary>
    /// Whether the orphan cleanup service is enabled
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How often to run the cleanup scan (default: daily)
    /// </summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromDays(1);

    /// <summary>
    /// Initial delay before first cleanup run (default: 5 minutes)
    /// </summary>
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Whether to automatically delete orphaned files (default: false - report only)
    /// </summary>
    public bool AutoDeleteOrphans { get; set; } = false;

    /// <summary>
    /// Minimum age of orphaned files before considering for deletion (default: 7 days)
    /// </summary>
    public TimeSpan MinimumOrphanAge { get; set; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Maximum number of files to process per run (default: 1000)
    /// </summary>
    public int MaxFilesPerRun { get; set; } = 1000;

    /// <summary>
    /// Paths to exclude from orphan detection (e.g., system folders)
    /// </summary>
    public List<string> ExcludedPaths { get; set; } = new();
}

/// <summary>
/// Information about an orphaned file
/// </summary>
public class OrphanedFileInfo
{
    public string Path { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTimeOffset LastModifiedUtc { get; set; }
    public string? ContentType { get; set; }
}