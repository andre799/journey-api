namespace Journey.Contracts.Locations;

public record CreateLocationRequest(
    string Name,
    string Country,
    string CountryCode,
    string TimeZoneId,
    bool IsActive = true);
