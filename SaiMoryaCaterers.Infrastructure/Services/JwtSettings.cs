namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "SaiMoryaCaterers.API";
    public string Audience { get; set; } = "SaiMoryaCaterers.Web";
    public int AccessTokenExpirationMinutes { get; set; } = 30;
    public int RefreshTokenExpirationDays { get; set; } = 7;
}
