using System.Security.Claims;
using Journey.Contracts.Journeys;
using Journey.Data;
using Journey.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Journey.Routes
{
    public static class JourneyRoute
    {
        public static void JourneyRoutes(this WebApplication app)
        {
            var route = app.MapGroup("/journeys")
                .WithTags("Journeys")
                .RequireAuthorization();

            route.MapGet("/open", async (ClaimsPrincipal principal, JourneyContext context) =>
            {
                var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    return Results.Unauthorized();
                }

                var openJourney = await context.JourneyRecords
                    .AsNoTracking()
                    .Include(item => item.User)
                    .Include(item => item.Location)
                    .Where(item => item.UserId == userId && item.EndedAtUtc == null)
                    .FirstOrDefaultAsync();

                if (openJourney is null)
                {
                    return Results.NoContent();
                }

                return Results.Ok(MapJourneyRecord(openJourney));
            });

            route.MapPost("/start", async (
                StartJourneyRequest request,
                ClaimsPrincipal principal,
                JourneyContext context) =>
            {
                var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    return Results.Unauthorized();
                }

                if (!Enum.IsDefined(request.WorkContext))
                {
                    return Results.BadRequest(new { message = "Work context is invalid." });
                }

                var user = await context.Users
                    .Include(item => item.BaseLocation)
                    .FirstOrDefaultAsync(item => item.Id == userId);

                if (user is null || !user.IsActive)
                {
                    return Results.Unauthorized();
                }

                var hasOpenJourney = await context.JourneyRecords
                    .AnyAsync(item => item.UserId == userId && item.EndedAtUtc == null);

                if (hasOpenJourney)
                {
                    return Results.Conflict(new { message = "You already have an open journey. Please end it before starting a new one." });
                }

                Guid effectiveLocationId;

                if (request.WorkContext == WorkContext.HomeOffice)
                {
                    effectiveLocationId = user.BaseLocationId;
                }
                else
                {
                    if (!request.LocationId.HasValue)
                    {
                        return Results.BadRequest(new { message = "Location is required for on-site or travel work context." });
                    }

                    var location = await context.Locations
                        .AsNoTracking()
                        .FirstOrDefaultAsync(item => item.Id == request.LocationId.Value);

                    if (location is null || !location.IsActive)
                    {
                        return Results.BadRequest(new { message = "Location is invalid or inactive." });
                    }

                    effectiveLocationId = location.Id;
                }

                var now = DateTime.UtcNow;

                var journeyRecord = new JourneyRecord
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    WorkContext = request.WorkContext,
                    LocationId = effectiveLocationId,
                    StartedAtUtc = now,
                    EndedAtUtc = null,
                    CreatedAtUtc = now
                };

                context.JourneyRecords.Add(journeyRecord);
                await context.SaveChangesAsync();

                journeyRecord.User = user;
                journeyRecord.Location = await context.Locations
                    .AsNoTracking()
                    .FirstAsync(item => item.Id == effectiveLocationId);

                return Results.Created($"/journeys/{journeyRecord.Id}", MapJourneyRecord(journeyRecord));
            });

            route.MapPost("/end", async (ClaimsPrincipal principal, JourneyContext context) =>
            {
                var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    return Results.Unauthorized();
                }

                var openJourney = await context.JourneyRecords
                    .Include(item => item.User)
                    .Include(item => item.Location)
                    .Where(item => item.UserId == userId && item.EndedAtUtc == null)
                    .FirstOrDefaultAsync();

                if (openJourney is null)
                {
                    return Results.BadRequest(new { message = "You do not have an open journey to end." });
                }

                openJourney.EndedAtUtc = DateTime.UtcNow;

                await context.SaveChangesAsync();

                return Results.Ok(MapJourneyRecord(openJourney));
            });

            route.MapGet("/me", async (ClaimsPrincipal principal, JourneyContext context) =>
            {
                var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!Guid.TryParse(userIdValue, out var userId))
                {
                    return Results.Unauthorized();
                }

                var journeys = await context.JourneyRecords
                    .AsNoTracking()
                    .Include(item => item.User)
                    .Include(item => item.Location)
                    .Where(item => item.UserId == userId)
                    .OrderByDescending(item => item.StartedAtUtc)
                    .ToListAsync();

                return Results.Ok(journeys.Select(MapJourneyRecord));
            });

            route.MapGet("/team", [Authorize(Policy = "ManagerOnly")] async (JourneyContext context) =>
            {
                var journeys = await context.JourneyRecords
                    .AsNoTracking()
                    .Include(item => item.User)
                    .Include(item => item.Location)
                    .OrderByDescending(item => item.StartedAtUtc)
                    .ToListAsync();

                return Results.Ok(journeys.Select(MapJourneyRecord));
            });
        }

        private static JourneyRecordResponse MapJourneyRecord(JourneyRecord record)
        {
            return new JourneyRecordResponse(
                record.Id,
                record.UserId,
                record.User.Name,
                record.WorkContext,
                record.LocationId,
                record.Location.Name,
                record.Location.CountryCode,
                record.StartedAtUtc,
                record.EndedAtUtc,
                record.CreatedAtUtc);
        }
    }
}
