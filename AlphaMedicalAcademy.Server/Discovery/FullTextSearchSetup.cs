using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Discovery;

/// <summary>
/// Creates the SQL Server full-text catalog and index that back the optimized course search.
/// This is idempotent and safe to call on every startup. If full-text is unavailable (for example
/// on a SQL Server edition without full-text support), the failure is swallowed and the discovery
/// search transparently falls back to a LIKE scan.
/// </summary>
public static class FullTextSearchSetup
{
    private const string CatalogName = "AlphaFullTextCatalog";

    private const string Sql = @"
IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'AlphaFullTextCatalog')
    CREATE FULLTEXT CATALOG AlphaFullTextCatalog AS DEFAULT;
IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.Courses'))
    CREATE FULLTEXT INDEX ON dbo.Courses(Title, ShortDescription, FullDescription, Keywords)
    KEY INDEX PK_Courses ON AlphaFullTextCatalog;";

    public static async Task<bool> EnsureAsync(ApplicationDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(Sql, cancellationToken);
            logger.LogInformation("Full-text search index for Courses is ready ({Catalog}).", CatalogName);
            return true;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Full-text search could not be configured; course search will use a LIKE fallback until it is available.");
            return false;
        }
    }
}