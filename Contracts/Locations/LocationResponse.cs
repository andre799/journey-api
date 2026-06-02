namespace Journey.Contracts.Locations;

public record LocationResponse(
    Guid Id,
    string Name,
    string Country,
    string CountryCode,
    string TimeZoneId,
    bool IsActive);
