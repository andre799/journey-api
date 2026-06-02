using Journey.Contracts.Users;

namespace Journey.Contracts.Auth;

public record LoginResponse(string Token, DateTime ExpiresAtUtc, UserResponse User);
