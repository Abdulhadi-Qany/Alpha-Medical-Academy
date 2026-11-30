namespace AlphaMedicalAcademy.Server.Auth;

public sealed class JwtSettings
{
    public const string SectionName = "Authentication:Jwt";

    public string Issuer { get; set; } = "AlphaMedicalAcademy";

    public string Audience { get; set; } = "AlphaMedicalAcademy.Client";

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 10;

    public int RefreshTokenDays { get; set; } = 14;

    public int RememberMeRefreshDays { get; set; } = 30;
}
