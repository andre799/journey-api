using Journey.Models;

namespace Journey.Services.Auth;

public interface IJwtTokenService
{
    string GenerateToken(User user);
}
