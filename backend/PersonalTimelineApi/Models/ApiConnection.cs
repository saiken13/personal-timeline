using System.ComponentModel.DataAnnotations;

namespace PersonalTimelineApi.Models
{
    public class ApiConnection
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        // Navigation property so AppDbContext's relationships compile
        public User? User { get; set; }

        // Must match the string ids in your TS union:
        // 'github' | 'spotify' | 'steam' | 'myfitnesspal' | 'google' | 'strava'
        [Required]
        public string Provider { get; set; } = default!;

        public bool IsActive { get; set; } = true;

        // Access token for OAuth providers (Spotify, Strava, etc.)
        public string? AccessToken { get; set; }

        // 🔹 NEW: Refresh token for long-lived connections (Spotify, Strava, etc.)
        public string? RefreshToken { get; set; }

        // When the record was first created in the DB
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // When the user actually connected / authorized
        public DateTime? ConnectedAt { get; set; }

        // For syncing status
        public DateTime? LastSyncAt { get; set; }

        // 🔹 When the access token expires (so we can refresh it)
        public DateTime? TokenExpiresAt { get; set; }

        // JSON blob for provider-specific settings
        public string? SettingsJson { get; set; }
    }
}
