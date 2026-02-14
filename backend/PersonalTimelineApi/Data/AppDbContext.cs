using Microsoft.EntityFrameworkCore;
using PersonalTimelineApi.Models;

namespace PersonalTimelineApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<TimelineEntry> TimelineEntries => Set<TimelineEntry>();
    public DbSet<ApiConnection> ApiConnections => Set<ApiConnection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Relationships
        modelBuilder.Entity<User>()
            .HasMany(u => u.TimelineEntries)
            .WithOne(e => e.User!)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<User>()
            .HasMany(u => u.ApiConnections)
            .WithOne(c => c.User!)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Simple seed user (id = 1) so we can use UserId=1 now
        var now = DateTime.UtcNow;
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                OAuthProvider = "dev",
                OAuthId = "local-1",
                Email = "demo@example.com",
                DisplayName = "Demo User",
                ProfileImageUrl = null,
                CreatedAt = now,
                LastLoginAt = now
            }
        );
    }
}
