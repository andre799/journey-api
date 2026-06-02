namespace Journey.Models;

public class Location
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Country { get; set; } = null!;
    public string CountryCode { get; set; } = null!;
    public string TimeZoneId { get; set; } = null!;
    public bool IsActive { get; set; } = true;

    public ICollection<User> Users { get; set; } = [];
    public ICollection<JourneyRecord> JourneyRecords { get; set; } = [];
}
