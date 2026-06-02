using Journey.Configuration;
using Journey.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Journey.Data;

public static class JourneyDbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        var context = provider.GetRequiredService<JourneyContext>();
        var passwordHasher = provider.GetRequiredService<IPasswordHasher<User>>();
        var adminOptions = provider.GetRequiredService<IOptions<InitialAdminOptions>>().Value;

        await context.Database.MigrateAsync(cancellationToken);

        var initialLocations = new[]
        {
            new Location
            {
                Id = Guid.NewGuid(),
                Name = "Brasil",
                Country = "Brasil",
                CountryCode = "BR",
                TimeZoneId = "America/Sao_Paulo",
                IsActive = true
            },
            new Location
            {
                Id = Guid.NewGuid(),
                Name = "Espanha",
                Country = "Espanha",
                CountryCode = "ES",
                TimeZoneId = "Europe/Madrid",
                IsActive = true
            },
            new Location
            {
                Id = Guid.NewGuid(),
                Name = "Itália",
                Country = "Itália",
                CountryCode = "IT",
                TimeZoneId = "Europe/Rome",
                IsActive = true
            }
        };

        foreach (var initialLocation in initialLocations)
        {
            var locationExists = await context.Locations.AnyAsync(
                item => item.Name == initialLocation.Name && item.CountryCode == initialLocation.CountryCode,
                cancellationToken);

            if (!locationExists)
            {
                context.Locations.Add(initialLocation);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        var location = await context.Locations
            .FirstOrDefaultAsync(
                item => item.Name == adminOptions.DefaultLocationName && item.CountryCode == adminOptions.DefaultCountryCode,
                cancellationToken);

        if (location is null)
        {
            location = new Location
            {
                Id = Guid.NewGuid(),
                Name = adminOptions.DefaultLocationName,
                Country = adminOptions.DefaultCountry,
                CountryCode = adminOptions.DefaultCountryCode,
                TimeZoneId = adminOptions.DefaultTimeZoneId,
                IsActive = true
            };

            context.Locations.Add(location);
            await context.SaveChangesAsync(cancellationToken);
        }

        var normalizedEmail = adminOptions.Email.Trim().ToLowerInvariant();

        var adminUser = await context.Users
            .FirstOrDefaultAsync(user => user.Email == normalizedEmail, cancellationToken);

        if (adminUser is not null)
        {
            return;
        }

        adminUser = new User
        {
            Id = Guid.NewGuid(),
            Name = adminOptions.Name,
            Email = normalizedEmail,
            Role = UserRole.Manager,
            BaseLocationId = location.Id,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, adminOptions.Password);

        context.Users.Add(adminUser);
        await context.SaveChangesAsync(cancellationToken);
    }
}
