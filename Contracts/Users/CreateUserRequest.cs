using Journey.Models;

namespace Journey.Contracts.Users;

public record CreateUserRequest(
    string Name,
    string Email,
    string Password,
    UserRole Role,
    Guid BaseLocationId,
    bool IsActive = true);
