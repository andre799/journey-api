namespace Journey.Configuration;

public class InitialAdminOptions
{
    public const string SectionName = "InitialAdmin";

    public string Name { get; set; } = "Journey Admin";
    public string Email { get; set; } = "admin@journey.local";
    public string Password { get; set; } = "Admin@123456";
    public string DefaultLocationName { get; set; } = "Brazil HQ";
    public string DefaultCountry { get; set; } = "Brazil";
    public string DefaultCountryCode { get; set; } = "BR";
    public string DefaultTimeZoneId { get; set; } = "America/Sao_Paulo";
}
