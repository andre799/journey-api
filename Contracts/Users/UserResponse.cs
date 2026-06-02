using Journey.Models;

namespace Journey.Contracts.Users;

public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    UserRole Role,
    Guid BaseLocationId,
    string BaseLocationName,
    string BaseLocationCountryCode,
    bool IsActive,
    DateTime CreatedAtUtc);
