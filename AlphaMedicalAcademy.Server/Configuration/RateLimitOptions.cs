namespace AlphaMedicalAcademy.Server.Configuration;

// Configurable rate-limit policy. Per-IP limits require ForwardedHeaders to be
// configured correctly behind a reverse proxy (see Program.cs).
public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimit";

    // Global per-IP ceiling applied to every endpoint (requests per minute).
    public int GlobalPermitPerMinute { get; set; } = 600;

    // Stricter per-IP ceiling for authentication endpoints (requests per minute).
    public int AuthPermitPerMinute { get; set; } = 10;
}