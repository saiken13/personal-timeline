using Microsoft.EntityFrameworkCore;
using PersonalTimelineApi.Data;
using PersonalTimelineApi.Models;

namespace PersonalTimelineApi.Endpoints;

public static class ConnectionEndpoints
{
    public static void MapConnectionEndpoints(this WebApplication app)
    {
        // GET /api/connections?userId=1
        app.MapGet("/api/connections", async (int userId, AppDbContext db) =>
        {
            var items = await db.ApiConnections
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.Provider)
                .ToListAsync();

            return Results.Ok(items);
        });

        

        // POST /api/connections/{provider}/toggle?userId=1
        app.MapPost("/api/connections/{provider}/toggle",
            async (string provider, int userId, AppDbContext db) =>
            {
                provider = provider.ToLowerInvariant();

                var existing = await db.ApiConnections
                    .FirstOrDefaultAsync(c =>
                        c.UserId == userId && c.Provider == provider);

                if (existing is null)
                {
                    var connection = new ApiConnection
                    {
                        UserId = userId,
                        Provider = provider,
                        ConnectedAt = DateTime.UtcNow,
                    };

                    db.ApiConnections.Add(connection);
                    await db.SaveChangesAsync();

                    return Results.Ok(new
                    {
                        connected = true,
                        connection
                    });
                }
                else
                {
                    db.ApiConnections.Remove(existing);
                    await db.SaveChangesAsync();

                    return Results.Ok(new
                    {
                        connected = false
                    });
                }
            });
    }
}
