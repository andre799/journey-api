using System.Security.Claims;
using Journey.Configuration;
using Journey.Contracts.Auth;
using Journey.Contracts.Users;
using Journey.Data;
using Journey.Models;
using Journey.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Journey.Routes
{
    public static class UserRoute
    {
        public static void UserRoutes(this WebApplication app)
        {
            var route = app.MapGroup("/users").WithTags("Users");

            route.MapPost("/login", async (
                LoginRequest request,
                JourneyContext context,
                IPasswordHasher<User> passwordHasher,
                IJwtTokenService tokenService,
                IOptions<JwtOptions> jwtOptions) =>
            {
                if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                {
                    return Results.BadRequest(new { message = "E-mail and password are required." });
                }

                var email = request.Email.Trim().ToLowerInvariant();

                var user = await context.Users
                    .Include(item => item.BaseLocation)
                    .FirstOrDefaultAsync(item => item.Email == email);

                if (user is null || !user.IsActive)
                {
                    return Results.Unauthorized();
                }

                var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

                if (verificationResult == PasswordVerificationResult.Failed)
                {
                    return Results.Unauthorized();
                }

                var expiresAtUtc = DateTime.UtcNow.AddMinutes(jwtOptions.Value.ExpirationInMinutes);
                var token = tokenService.GenerateToken(user);

                return Results.Ok(new LoginResponse(token, expiresAtUtc, MapUser(user)));
            })
            .AllowAnonymous();

            route.MapGet("/me", [Authorize] async (ClaimsPrincipal principal, JourneyContext context) =>
            {
                var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    return Results.Unauthorized();
                }

                var user = await context.Users
                    .Include(item => item.BaseLocation)
                    .FirstOrDefaultAsync(item => item.Id == userId);

                return user is null ? Results.NotFound() : Results.Ok(MapUser(user));
            });

            route.MapGet("/", [Authorize(Policy = "ManagerOnly")] async (JourneyContext context) =>
            {
                var users = await context.Users
                    .AsNoTracking()
                    .Include(item => item.BaseLocation)
                    .OrderBy(item => item.Name)
                    .ToListAsync();

                return Results.Ok(users.Select(MapUser));
            });

            route.MapGet("/{id:guid}", [Authorize(Policy = "ManagerOnly")] async (Guid id, JourneyContext context) =>
            {
                var user = await context.Users
                    .AsNoTracking()
                    .Include(item => item.BaseLocation)
                    .FirstOrDefaultAsync(item => item.Id == id);

                return user is null ? Results.NotFound() : Results.Ok(MapUser(user));
            });

            route.MapPost("/", [Authorize(Policy = "ManagerOnly")] async (
                CreateUserRequest request,
                JourneyContext context,
                IPasswordHasher<User> passwordHasher) =>
            {
                if (string.IsNullOrWhiteSpace(request.Name))
                {
                    return Results.BadRequest(new { message = "Name is required." });
                }

                if (string.IsNullOrWhiteSpace(request.Email))
                {
                    return Results.BadRequest(new { message = "E-mail is required." });
                }

                if (string.IsNullOrWhiteSpace(request.Password))
                {
                    return Results.BadRequest(new { message = "Password is required." });
                }

                if (!Enum.IsDefined(request.Role))
                {
                    return Results.BadRequest(new { message = "Role is invalid." });
                }

                var email = request.Email.Trim().ToLowerInvariant();

                var emailAlreadyExists = await context.Users.AnyAsync(item => item.Email == email);

                if (emailAlreadyExists)
                {
                    return Results.Conflict(new { message = "A user with this e-mail already exists." });
                }

                var baseLocation = await context.Locations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(item => item.Id == request.BaseLocationId && item.IsActive);

                if (baseLocation is null)
                {
                    return Results.BadRequest(new { message = "Base location is invalid or inactive." });
                }

                var user = new User
                {
                    Id = Guid.NewGuid(),
                    Name = request.Name.Trim(),
                    Email = email,
                    Role = request.Role,
                    BaseLocationId = request.BaseLocationId,
                    IsActive = request.IsActive,
                    CreatedAtUtc = DateTime.UtcNow
                };

                user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

                context.Users.Add(user);
                await context.SaveChangesAsync();

                user.BaseLocation = baseLocation;

                return Results.Created($"/users/{user.Id}", MapUser(user));
            });

            route.MapDelete("/{id:guid}", [Authorize(Policy = "ManagerOnly")] async (
                Guid id,
                ClaimsPrincipal principal,
                JourneyContext context) =>
            {
                var currentUserIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);

                if (Guid.TryParse(currentUserIdValue, out var currentUserId) && currentUserId == id)
                {
                    return Results.BadRequest(new { message = "You cannot delete your own user." });
                }

                var user = await context.Users.FirstOrDefaultAsync(item => item.Id == id);

                if (user is null)
                {
                    return Results.NotFound();
                }

                context.Users.Remove(user);

                try
                {
                    await context.SaveChangesAsync();
                    return Results.NoContent();
                }
                catch (DbUpdateException)
                {
                    return Results.Conflict(new { message = "This user cannot be deleted because there are related records linked to it." });
                }
            });

        }

        private static UserResponse MapUser(User user)
        {
            return new UserResponse(
                user.Id,
                user.Name,
                user.Email,
                user.Role,
                user.BaseLocationId,
                user.BaseLocation.Name,
                user.BaseLocation.CountryCode,
                user.IsActive,
                user.CreatedAtUtc);
        }
    }
}
