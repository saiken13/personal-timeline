// PersonalTimelineApi/Endpoints/ApiConnectionEndpoints.cs
using System.Net.Http;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PersonalTimelineApi.Data;
using PersonalTimelineApi.Models;

namespace PersonalTimelineApi.Endpoints;

public static class ApiConnectionEndpoints
{
    public static IEndpointRouteBuilder MapApiConnectionEndpoints(this IEndpointRouteBuilder routes)
    {
        // Base path: /api/connections
        var group = routes.MapGroup("/api/connections");

        // Helper to get current user id from cookie
        static bool TryGetUserIdFromCookie(HttpContext http, out int userId)
        {
            userId = 0;
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId))
            {
                return false;
            }

            return int.TryParse(rawId, out userId);
        }

        // ----------------------------------------------
        // GET /api/connections
        // Returns all *active* connections for the current user.
        // ----------------------------------------------
        group.MapGet("", async (HttpContext http, AppDbContext db) =>
        {
            if (!TryGetUserIdFromCookie(http, out var userId))
            {
                return Results.Unauthorized();
            }

            var rows = await db.ApiConnections
                .Where(c => c.UserId == userId && c.IsActive)
                .ToListAsync();

            var payload = rows.Select(c => new
            {
                id = c.Id,
                userId = c.UserId,
                provider = c.Provider,
                isActive = c.IsActive,
                lastSyncAt = c.LastSyncAt,
                connectedAt = c.ConnectedAt,
                createdAt = c.CreatedAt,
                // 🔹 include expiry so UI / debugging can see when Spotify token dies
                tokenExpiresAt = c.TokenExpiresAt
            });

            return Results.Ok(payload);
        });

        // ----------------------------------------------
        // POST /api/connections/toggle?provider=spotify
        //
        // - If no row exists for (userId, provider) → create one, IsActive = true.
        // - If row exists → flip IsActive.
        // - When turning OFF, clear all timeline entries for that provider.
        // ----------------------------------------------
        group.MapPost("/toggle", async (
            HttpContext http,
            string provider,
            AppDbContext db) =>
        {
            if (!TryGetUserIdFromCookie(http, out var userId))
            {
                return Results.Unauthorized();
            }

            provider = provider.ToLowerInvariant();

            var existing = await db.ApiConnections
                .FirstOrDefaultAsync(c => c.UserId == userId && c.Provider == provider);

            var wasActive = existing?.IsActive ?? false;

            if (existing == null)
            {
                // First–time connect: create a new active row
                existing = new ApiConnection
                {
                    UserId = userId,
                    Provider = provider,
                    IsActive = true,
                    ConnectedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                db.ApiConnections.Add(existing);
            }
            else
            {
                // Toggle active flag
                existing.IsActive = !existing.IsActive;

                if (existing.IsActive && existing.ConnectedAt == null)
                {
                    existing.ConnectedAt = DateTime.UtcNow;
                }
            }

            await db.SaveChangesAsync();

            // If we just turned it OFF, remove timeline entries for this provider
            if (wasActive && !existing.IsActive)
            {
                await ClearTimelineForProviderAsync(db, userId, provider);
            }

            var isActive = existing.IsActive;

            return Results.Ok(new
            {
                connected = isActive,
                connection = isActive
                    ? new
                    {
                        id = existing.Id,
                        userId = existing.UserId,
                        provider = existing.Provider,
                        isActive = existing.IsActive,
                        lastSyncAt = existing.LastSyncAt,
                        connectedAt = existing.ConnectedAt,
                        createdAt = existing.CreatedAt,
                        tokenExpiresAt = existing.TokenExpiresAt
                    }
                    : null
            });
        });

        // ----------------------------------------------
        // POST /api/connections/sync?provider=spotify|steam|strava|github
        //
        //  - spotify: real sync via Spotify Web API (helper in AuthEndpoints)
        //  - steam  : real sync via Steam Web API
        //  - strava : real sync via Strava Web API
        //  - github : mark as synced + recent repo entry
        // ----------------------------------------------
        group.MapPost("/sync", async (
            HttpContext http,
            string provider,
            AppDbContext db,
            IHttpClientFactory httpClientFactory,
            IConfiguration config) =>
        {
            if (!TryGetUserIdFromCookie(http, out var userId))
            {
                return Results.Unauthorized();
            }

            provider = provider.ToLowerInvariant();

            var conn = await db.ApiConnections
                .FirstOrDefaultAsync(c => c.UserId == userId && c.Provider == provider && c.IsActive);

            if (conn == null)
            {
                return Results.BadRequest(new { error = "No active connection to sync." });
            }

            var httpClient = httpClientFactory.CreateClient();

            switch (provider)
            {
                case "github":
                    Console.WriteLine($"[Sync] GitHub sync for user {userId}");
                    // Try to get login from GitHub API as part of sync
                    httpClient.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", conn.AccessToken);
                    httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("PersonalTimelineApp/1.0");

                    using (var userResp = await httpClient.GetAsync("https://api.github.com/user"))
                    {
                        if (userResp.IsSuccessStatusCode)
                        {
                            var userJson = await userResp.Content.ReadAsStringAsync();
                            using var userDoc = JsonDocument.Parse(userJson);
                            var root = userDoc.RootElement;
                            var login = root.TryGetProperty("login", out var loginProp)
                                ? loginProp.GetString() ?? "github-user"
                                : "github-user";

                            await AuthEndpoints.SyncGithubRecentAsync(db, httpClient, userId, login);
                        }
                        else
                        {
                            Console.WriteLine($"[Sync] Failed to fetch GitHub user profile. Status {(int)userResp.StatusCode}");
                        }
                    }

                    conn.LastSyncAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                    break;

                case "spotify":
                    Console.WriteLine($"[Sync] Spotify sync for user {userId}");

                    // 🔹 Ensure we have a valid (non-expired) Spotify token
                    if (string.IsNullOrWhiteSpace(conn.AccessToken))
                    {
                        Console.WriteLine("[Sync] No Spotify access token – trying refresh.");
                        var refreshed = await AuthEndpoints.RefreshSpotifyTokenAsync(db, httpClient, config, conn);
                        if (!refreshed || string.IsNullOrWhiteSpace(conn.AccessToken))
                        {
                            return Results.BadRequest(new
                            {
                                error = "No valid Spotify token. Please disconnect and reconnect Spotify."
                            });
                        }
                    }
                    else if (conn.TokenExpiresAt.HasValue &&
                             conn.TokenExpiresAt.Value <= DateTime.UtcNow.AddMinutes(-1))
                    {
                        Console.WriteLine("[Sync] Spotify token appears expired; refreshing.");
                        await AuthEndpoints.RefreshSpotifyTokenAsync(db, httpClient, config, conn);
                    }

                    // First attempt with current/possibly refreshed token
                    var ok = await AuthEndpoints.SyncSpotifyRecentAsync(db, httpClient, userId, conn.AccessToken!);
                    if (!ok)
                    {
                        // Maybe token just expired now – try one more refresh + retry
                        Console.WriteLine("[Sync] Spotify sync failed; trying one refresh + retry.");
                        var refreshed = await AuthEndpoints.RefreshSpotifyTokenAsync(db, httpClient, config, conn);
                        if (refreshed && !string.IsNullOrWhiteSpace(conn.AccessToken))
                        {
                            ok = await AuthEndpoints.SyncSpotifyRecentAsync(db, httpClient, userId, conn.AccessToken!);
                        }
                    }

                    conn.LastSyncAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                    break;

                case "steam":
                    Console.WriteLine($"[Sync] Steam sync for user {userId}");
                    await SyncSteamRecentAsync(db, httpClient, config, userId);
                    conn.LastSyncAt = DateTime.UtcNow;
                    await db.SaveChangesAsync();
                    break;

                case "strava":
                if (string.IsNullOrWhiteSpace(conn.AccessToken))
                {
                    return Results.BadRequest(new { error = "No access token stored for Strava." });
                }

                Console.WriteLine($"[Sync] Strava sync for user {userId}");
                await AuthEndpoints.SyncStravaRecentAsync(db, httpClient, userId, conn.AccessToken!);
                conn.LastSyncAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                break;

            }

            return Results.Ok(new { synced = true });
        });

        // ----------------------------------------------
        // DEV HELPER
        // DELETE /api/connections/reset
        // Clears all ApiConnections for the current user.
        // ----------------------------------------------
        group.MapDelete("/reset", async (HttpContext http, AppDbContext db) =>
        {
            if (!TryGetUserIdFromCookie(http, out var userId))
            {
                return Results.Unauthorized();
            }

            var rows = await db.ApiConnections
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (rows.Count == 0)
            {
                return Results.NoContent();
            }

            db.ApiConnections.RemoveRange(rows);
            await db.SaveChangesAsync();

            return Results.Ok(new { cleared = rows.Count });
        });

        return routes;
    }

    private static async Task ClearTimelineForProviderAsync(
        AppDbContext db,
        int userId,
        string provider)
    {
        provider = provider.ToLowerInvariant();

        var entries = await db.TimelineEntries
            .Where(e => e.UserId == userId && e.SourceApi == provider)
            .ToListAsync();

        if (entries.Count == 0)
        {
            return;
        }

        db.TimelineEntries.RemoveRange(entries);
        await db.SaveChangesAsync();
    }

    // ---------------------------
    // REAL STEAM SYNC
    // ---------------------------
    private static async Task SyncSteamRecentAsync(
        AppDbContext db,
        HttpClient http,
        IConfiguration config,
        int userId)
    {
        var apiKey = config["OAuth:Steam:ApiKey"];
        var steamId = config["OAuth:Steam:SteamId"];

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(steamId))
        {
            Console.WriteLine("[SteamSync] Missing Steam ApiKey or SteamId in configuration.");
            return;
        }

        // ---------- 1) Try recently played ----------
        var recentUrl =
            $"https://api.steampowered.com/IPlayerService/GetRecentlyPlayedGames/v1/?" +
            $"key={apiKey}&steamid={steamId}&count=1&format=json";

        Console.WriteLine($"[SteamSync] Requesting recent games: {recentUrl}");

        var resp = await http.GetAsync(recentUrl);
        string json = await resp.Content.ReadAsStringAsync();

        if (resp.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("response", out var responseElem) &&
                responseElem.TryGetProperty("games", out var gamesElem) &&
                gamesElem.ValueKind == JsonValueKind.Array &&
                gamesElem.GetArrayLength() > 0)
            {
                Console.WriteLine("[SteamSync] Found recently played game; using that.");
                var first = gamesElem.EnumerateArray().First();

                await SaveSteamEntryFromGameJson(db, userId, first);
                return;
            }

            Console.WriteLine("[SteamSync] No recently played games found (total_count = 0).");
        }
        else
        {
            Console.WriteLine($"[SteamSync] Recent games API failed with status {(int)resp.StatusCode}");
        }

        // ---------- 2) Fallback: most-played owned game ----------
        var ownedUrl =
            $"https://api.steampowered.com/IPlayerService/GetOwnedGames/v1/?" +
            $"key={apiKey}&steamid={steamId}&include_appinfo=1&include_played_free_games=1&format=json";

        Console.WriteLine($"[SteamSync] Falling back to owned games: {ownedUrl}");

        var ownedResp = await http.GetAsync(ownedUrl);
        var ownedJson = await ownedResp.Content.ReadAsStringAsync();

        if (!ownedResp.IsSuccessStatusCode)
        {
            Console.WriteLine($"[SteamSync] Owned games API failed with status {(int)ownedResp.StatusCode}");
            return;
        }

        using var ownedDoc = JsonDocument.Parse(ownedJson);

        if (!ownedDoc.RootElement.TryGetProperty("response", out var ownedResponse) ||
            !ownedResponse.TryGetProperty("games", out var ownedGamesElem) ||
            ownedGamesElem.ValueKind != JsonValueKind.Array)
        {
            Console.WriteLine("[SteamSync] No 'games' array in owned games response.");
            return;
        }

        JsonElement? bestGame = null;
        int bestPlaytimeForever = 0;

        foreach (var game in ownedGamesElem.EnumerateArray())
        {
            if (game.ValueKind != JsonValueKind.Object) continue;
            if (!game.TryGetProperty("playtime_forever", out var ptProp) ||
                !ptProp.TryGetInt32(out var ptMinutes)) continue;
            if (ptMinutes <= 0) continue;

            if (ptMinutes > bestPlaytimeForever)
            {
                bestPlaytimeForever = ptMinutes;
                bestGame = game;
            }
        }

        if (bestGame is null)
        {
            Console.WriteLine("[SteamSync] No owned game with playtime > 0 found.");
            return;
        }

        Console.WriteLine("[SteamSync] Using most-played owned game for timeline.");
        await SaveSteamEntryFromGameJson(db, userId, bestGame.Value);
    }

    // Helper: take a Steam "game" JSON object and write a single timeline entry.
    private static async Task SaveSteamEntryFromGameJson(
    AppDbContext db,
    int userId,
    JsonElement game)
{
    var name = game.TryGetProperty("name", out var nameProp)
        ? nameProp.GetString() ?? "Steam game"
        : "Steam game";

    int appId = 0;
    if (game.TryGetProperty("appid", out var appIdProp) &&
        appIdProp.TryGetInt32(out var idVal))
    {
        appId = idVal;
    }

    int playtime2weeks = 0;
    if (game.TryGetProperty("playtime_2weeks", out var p2wProp) &&
        p2wProp.TryGetInt32(out var v2))
    {
        playtime2weeks = v2;
    }

    int playtimeForever = 0;
    if (game.TryGetProperty("playtime_forever", out var pfProp) &&
        pfProp.TryGetInt32(out var vF))
    {
        playtimeForever = vF;
    }

    double hours2weeks = playtime2weeks / 60.0;
    double hoursForever = playtimeForever / 60.0;

    var existing = await db.TimelineEntries
        .Where(e => e.UserId == userId && e.SourceApi == "steam")
        .ToListAsync();

    if (existing.Count > 0)
    {
        db.TimelineEntries.RemoveRange(existing);
    }

    var now = DateTime.UtcNow;

    var desc = $"You played '{name}' on Steam.";
    if (playtime2weeks > 0)
    {
        desc += $" Last 2 weeks: {hours2weeks:F1} hours.";
    }
    if (playtimeForever > 0)
    {
        desc += $" Total playtime: {hoursForever:F1} hours.";
    }

    // NEW: Steam store URL
    string? steamUrl = appId > 0
        ? $"https://store.steampowered.com/app/{appId}/"
        : null;

    db.TimelineEntries.Add(new TimelineEntry
    {
        UserId = userId,
        Title = $"Steam: {name}",
        Description = desc,
        EventDate = now,
        EntryType = "Activity",
        Category = "Gaming",
        SourceApi = "steam",
        ExternalId = appId > 0 ? appId.ToString() : null,
        ExternalUrl = steamUrl,
        CreatedAt = now,
        UpdatedAt = now
    });

    await db.SaveChangesAsync();
    Console.WriteLine("[SteamSync] Saved Steam timeline entry.");
}


    // ---------------------------
    // REAL STRAVA SYNC (most recent activity)
    // ---------------------------
    
   
}
