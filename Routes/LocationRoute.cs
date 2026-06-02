using Journey.Contracts.Locations;
using Journey.Data;
using Journey.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Journey.Routes;

public static class LocationRoute
{
    public static void LocationRoutes(this WebApplication app)
    {
        var publicRoute = app.MapGroup("/locations")
            .WithTags("Locations")
            .RequireAuthorization();

        publicRoute.MapGet("/active", async (JourneyContext context) =>
        {
            var activeLocations = await context.Locations
                .AsNoTracking()
                .Where(item => item.IsActive)
                .OrderBy(item => item.Name)
                .ToListAsync();

            return Results.Ok(activeLocations.Select(MapLocation));
        });

        var route = app.MapGroup("/locations")
            .WithTags("Locations")
            .RequireAuthorization("ManagerOnly");

        route.MapGet("/", async (JourneyContext context) =>
        {
            var locations = await context.Locations
                .AsNoTracking()
                .OrderBy(item => item.Name)
                .ToListAsync();

            return Results.Ok(locations.Select(MapLocation));
        });

        route.MapGet("/{id:guid}", async (Guid id, JourneyContext context) =>
        {
            var location = await context.Locations
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == id);

            return location is null ? Results.NotFound() : Results.Ok(MapLocation(location));
        });

        route.MapPost("/", async (CreateLocationRequest request, JourneyContext context) =>
        {
            var validationResult = await ValidateLocationAsync(
                context,
                request.Name,
                request.Country,
                request.CountryCode,
                request.TimeZoneId);

            if (validationResult is not null)
            {
                return validationResult;
            }

            var normalizedName = request.Name.Trim();
            var normalizedCountry = request.Country.Trim();
            var normalizedCountryCode = request.CountryCode.Trim().ToUpperInvariant();
            var normalizedTimeZoneId = request.TimeZoneId.Trim();

            var duplicateLocation = await context.Locations.AnyAsync(item =>
                item.Name == normalizedName && item.CountryCode == normalizedCountryCode);

            if (duplicateLocation)
            {
                return Results.Conflict(new { message = "A location with this name and country code already exists." });
            }

            var location = new Location
            {
                Id = Guid.NewGuid(),
                Name = normalizedName,
                Country = normalizedCountry,
                CountryCode = normalizedCountryCode,
                TimeZoneId = normalizedTimeZoneId,
                IsActive = request.IsActive
            };

            context.Locations.Add(location);
            await context.SaveChangesAsync();

            return Results.Created($"/locations/{location.Id}", MapLocation(location));
        });

        route.MapPut("/{id:guid}", async (Guid id, UpdateLocationRequest request, JourneyContext context) =>
        {
            var validationResult = await ValidateLocationAsync(
                context,
                request.Name,
                request.Country,
                request.CountryCode,
                request.TimeZoneId,
                id);

            if (validationResult is not null)
            {
                return validationResult;
            }

            var location = await context.Locations.FirstOrDefaultAsync(item => item.Id == id);

            if (location is null)
            {
                return Results.NotFound();
            }

            location.Name = request.Name.Trim();
            location.Country = request.Country.Trim();
            location.CountryCode = request.CountryCode.Trim().ToUpperInvariant();
            location.TimeZoneId = request.TimeZoneId.Trim();
            location.IsActive = request.IsActive;

            await context.SaveChangesAsync();

            return Results.Ok(MapLocation(location));
        });

        route.MapDelete("/{id:guid}", async (Guid id, JourneyContext context) =>
        {
            var location = await context.Locations.FirstOrDefaultAsync(item => item.Id == id);

            if (location is null)
            {
                return Results.NotFound();
            }

            context.Locations.Remove(location);

            try
            {
                await context.SaveChangesAsync();
                return Results.NoContent();
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { message = "This location cannot be deleted because there are related records linked to it." });
            }
        });
    }

    private static async Task<IResult?> ValidateLocationAsync(
        JourneyContext context,
        string name,
        string country,
        string countryCode,
        string timeZoneId,
        Guid? currentLocationId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Results.BadRequest(new { message = "Name is required." });
        }

        if (string.IsNullOrWhiteSpace(country))
        {
            return Results.BadRequest(new { message = "Country is required." });
        }

        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return Results.BadRequest(new { message = "Country code is required." });
        }

        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return Results.BadRequest(new { message = "Time zone is required." });
        }

        var normalizedCountryCode = countryCode.Trim().ToUpperInvariant();
        var normalizedName = name.Trim();
        var normalizedTimeZoneId = timeZoneId.Trim();

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(normalizedTimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return Results.BadRequest(new { message = "Time zone is invalid." });
        }
        catch (InvalidTimeZoneException)
        {
            return Results.BadRequest(new { message = "Time zone is invalid." });
        }

        var duplicateLocation = await context.Locations.AnyAsync(item =>
            item.Name == normalizedName &&
            item.CountryCode == normalizedCountryCode &&
            (!currentLocationId.HasValue || item.Id != currentLocationId.Value));

        if (duplicateLocation)
        {
            return Results.Conflict(new { message = "A location with this name and country code already exists." });
        }

        return null;
    }

    private static LocationResponse MapLocation(Location location)
    {
        return new LocationResponse(
            location.Id,
            location.Name,
            location.Country,
            location.CountryCode,
            location.TimeZoneId,
            location.IsActive);
    }
}
