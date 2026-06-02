namespace Journey.Models;

public class JourneyRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public WorkContext WorkContext { get; set; }
    public Guid LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
