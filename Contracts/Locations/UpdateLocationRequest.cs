namespace Journey.Contracts.Locations;

public record UpdateLocationRequest(
    string Name,
    string Country,
    string CountryCode,
    string TimeZoneId,
    bool IsActive);
