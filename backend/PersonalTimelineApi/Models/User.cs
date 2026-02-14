using System.ComponentModel.DataAnnotations;

namespace PersonalTimelineApi.Models;

public class User
{
    public int Id { get; set; }

    [MaxLength(50)]
    public string OAuthProvider { get; set; } = string.Empty;

    [MaxLength(200)]
    public string OAuthId { get; set; } = string.Empty;

    [MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(150)]
    public string DisplayName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ProfileImageUrl { get; set; }

    // NEW: editable profile fields
    [MaxLength(40)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Bio { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime LastLoginAt { get; set; }

    // Navigation
    public ICollection<TimelineEntry> TimelineEntries { get; set; } = new List<TimelineEntry>();
    public ICollection<ApiConnection> ApiConnections { get; set; } = new List<ApiConnection>();
}
