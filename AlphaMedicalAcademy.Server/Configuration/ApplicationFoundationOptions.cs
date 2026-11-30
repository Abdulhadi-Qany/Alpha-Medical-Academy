namespace AlphaMedicalAcademy.Server.Configuration;

public sealed class ApplicationFoundationOptions
{
    public const string SectionName = "Foundation";
    public string ApiPublicBaseUrl { get; set; } = string.Empty;
    public string ClientBaseUrl { get; set; } = string.Empty;
    public IReadOnlyCollection<string> CorsOrigins { get; set; } = [];
    public bool ApplyMigrationsAtStartup { get; set; } = true;
}
