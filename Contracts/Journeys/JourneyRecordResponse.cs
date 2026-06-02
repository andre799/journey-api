using Journey.Models;

namespace Journey.Contracts.Journeys;

public record JourneyRecordResponse(
    Guid Id,
    Guid UserId,
    string UserName,
    WorkContext WorkContext,
    Guid LocationId,
    string LocationName,
    string LocationCountryCode,
    DateTime StartedAtUtc,
    DateTime? EndedAtUtc,
    DateTime CreatedAtUtc);
