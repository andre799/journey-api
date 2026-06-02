namespace Journey.Configuration;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Journey.Api";
    public string Audience { get; set; } = "Journey.Web";
    public string SecretKey { get; set; } = "journey-api-super-secret-key-change-me-123456";
    public int ExpirationInMinutes { get; set; } = 120;
}
