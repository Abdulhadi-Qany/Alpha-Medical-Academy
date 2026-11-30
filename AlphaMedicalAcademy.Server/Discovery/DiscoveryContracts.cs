namespace AlphaMedicalAcademy.Server.Discovery;

public record CourseDiscoveryResponse(
    Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl,
    Guid DepartmentId, string Department, string DepartmentSlug,
    Guid CategoryId, string Category, string CategorySlug,
    Guid? SubcategoryId, string? Subcategory, string? SubcategorySlug,
    string Difficulty, string Language, int DurationMinutes,
    decimal Price, decimal? DiscountPrice, bool CertificateAvailable,
    string? InstructorName, int EnrollmentCount, double AverageRating,
    int ReviewCount, DateTimeOffset CreatedAtUtc, DateTimeOffset? PublishedAtUtc);

public sealed record PagedCourseDiscoveryResponse(
    IReadOnlyCollection<CourseDiscoveryResponse> Items, int Page, int PageSize, int TotalCount);

public sealed record SpecialtyResponse(Guid Id, string Name, string Slug, int PublishedCourseCount);

public sealed record FacetOption(Guid Id, string Name, Guid? CategoryId);

public sealed record FacetsResponse(
    IReadOnlyCollection<string> Languages,
    IReadOnlyCollection<FacetOption> Subcategories,
    IReadOnlyCollection<FacetOption> Instructors);

public sealed record RecommendedCourseResponse(
    Guid Id, string Title, string Slug, string ShortDescription, string? ThumbnailUrl,
    Guid DepartmentId, string Department, string DepartmentSlug,
    Guid CategoryId, string Category, string CategorySlug,
    Guid? SubcategoryId, string? Subcategory, string? SubcategorySlug,
    string Difficulty, string Language, int DurationMinutes,
    decimal Price, decimal? DiscountPrice, bool CertificateAvailable,
    string? InstructorName, int EnrollmentCount, double AverageRating,
    int ReviewCount, DateTimeOffset CreatedAtUtc, DateTimeOffset? PublishedAtUtc,
    double Score, IReadOnlyList<string> Reasons)
    : CourseDiscoveryResponse(
        Id, Title, Slug, ShortDescription, ThumbnailUrl,
        DepartmentId, Department, DepartmentSlug,
        CategoryId, Category, CategorySlug,
        SubcategoryId, Subcategory, SubcategorySlug,
        Difficulty, Language, DurationMinutes,
        Price, DiscountPrice, CertificateAvailable,
        InstructorName, EnrollmentCount, AverageRating,
        ReviewCount, CreatedAtUtc, PublishedAtUtc);

public sealed record PagedRecommendationResponse(
    IReadOnlyCollection<RecommendedCourseResponse> Items, int Page, int PageSize, int TotalCount);