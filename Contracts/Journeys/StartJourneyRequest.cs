using Journey.Models;

namespace Journey.Contracts.Journeys;

public record StartJourneyRequest(
    WorkContext WorkContext,
    Guid? LocationId);
