namespace PersonalTimelineApi.Models;

public class TimelineEntry
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public DateTime EventDate { get; set; }

    // Achievement, Activity, Milestone, Memory
    public string EntryType { get; set; } = "Activity";

    public string Category { get; set; } = "General";

    public string? ImageUrl { get; set; }
    public string? ExternalUrl { get; set; }

    // spotify / steam / myfitnesspal / github / null
    public string? SourceApi { get; set; }
    public string? ExternalId { get; set; }

    // store JSON as text
    public string? Metadata { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
