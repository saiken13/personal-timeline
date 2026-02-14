// PersonalTimelineApi/Endpoints/AuthEndpoints.cs
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PersonalTimelineApi.Data;
using PersonalTimelineApi.Models;
using System.Net; // for HttpStatusCode


namespace PersonalTimelineApi.Endpoints;

public static class AuthEndpoints
{
    // state → provider ("github" / "google" / "spotify" / "strava")
    private static readonly ConcurrentDictionary<string, string> PendingStates = new();

    // Spotify only: state → userId
    private static readonly ConcurrentDictionary<string, int> SpotifyStateUserIds = new();

    // Strava only: state → userId
    private static readonly ConcurrentDictionary<string, int> StravaStateUserIds = new();

    // *** NEW: GitHub linking – state → existing logged-in userId
    private static readonly ConcurrentDictionary<string, int> GitHubStateUserIds = new();

    public record UpdateProfileRequest(
    string DisplayName,
    string? PhoneNumber,
    string? Bio,
    string? ProfileImageUrl);


    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/auth");

        // ================================
        //  /auth/me  → current user
        // ================================
        group.MapGet("/me", async (HttpContext http, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var user = await db.Users.FindAsync(userId);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new
            {
                id = user.Id,
                email = user.Email,
                displayName = user.DisplayName,
                profileImageUrl = user.ProfileImageUrl,
                oauthProvider = user.OAuthProvider,
                phoneNumber = user.PhoneNumber,
                bio = user.Bio
            });
        });


        // ================================
        //  /auth/logout
        // ================================
        group.MapPost("/logout", (HttpContext http) =>
        {
            if (http.Request.Cookies.ContainsKey("pt_user_id"))
            {
                http.Response.Cookies.Delete("pt_user_id");
            }

            return Results.Ok();
        });

        // ================================
//  /auth/me (PUT) → update profile
//  Allows changing display name, phone, bio, avatar URL.
//  Email & provider stay fixed.
// ================================
        group.MapPut("/me", async (
            UpdateProfileRequest request,
            HttpContext http,
            AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var user = await db.Users.FindAsync(userId);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            if (!string.IsNullOrWhiteSpace(request.DisplayName))
            {
                user.DisplayName = request.DisplayName.Trim();
            }

            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim();

            user.Bio = string.IsNullOrWhiteSpace(request.Bio)
                ? null
                : request.Bio.Trim();

            if (!string.IsNullOrWhiteSpace(request.ProfileImageUrl))
            {
                user.ProfileImageUrl = request.ProfileImageUrl.Trim();
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                id = user.Id,
                email = user.Email,
                displayName = user.DisplayName,
                profileImageUrl = user.ProfileImageUrl,
                oauthProvider = user.OAuthProvider,
                phoneNumber = user.PhoneNumber,
                bio = user.Bio
            });
        });


        // ================================
        //  GITHUB: /auth/github/start
        //  NOW SUPPORTS "LINK MODE"
        //  If pt_user_id exists → we remember that userId and link GitHub
        //  to that account in the callback, without changing the cookie.
        // ================================
        group.MapGet("/github/start", (HttpContext http, IConfiguration config) =>
        {
            var clientId = config["OAuth:GitHub:ClientId"];
            var callbackBase = config["OAuth:GitHub:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId))
            {
                return Results.Problem("GitHub OAuth is not configured (missing ClientId).");
            }

            int? currentUserId = null;
            if (http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) &&
                int.TryParse(rawId, out var parsed))
            {
                currentUserId = parsed;
            }

            var state = Guid.NewGuid().ToString("N");
            PendingStates[state] = "github";

            // If we started from a logged-in Google session, remember that user
            if (currentUserId.HasValue)
            {
                GitHubStateUserIds[state] = currentUserId.Value;
            }

            var redirectUri = $"{callbackBase}/auth/github/callback";

            var query = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["redirect_uri"] = redirectUri,
                ["scope"] = "read:user repo",
                ["state"] = state,
                ["allow_signup"] = "true"
            };

            var authorizeUrl =
                "https://github.com/login/oauth/authorize?" +
                string.Join("&", query.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value ?? "")}"));

            return Results.Redirect(authorizeUrl);
        });

        // ================================
        //  GOOGLE: /auth/google/start
        // ================================
        group.MapGet("/google/start", (IConfiguration config) =>
        {
            var clientId = config["OAuth:Google:ClientId"];
            var callbackBase = config["OAuth:Google:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId))
            {
                return Results.Problem("Google OAuth is not configured (missing ClientId).");
            }

            var state = Guid.NewGuid().ToString("N");
            PendingStates[state] = "google";

            var redirectUri = $"{callbackBase}/auth/google/callback";

            var query = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["redirect_uri"] = redirectUri,
                ["response_type"] = "code",
                ["scope"] = "openid email profile",
                ["state"] = state,
                ["access_type"] = "online",
                ["include_granted_scopes"] = "true"
            };

            var authorizeUrl =
                "https://accounts.google.com/o/oauth2/v2/auth?" +
                string.Join("&", query.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value ?? "")}"));

            return Results.Redirect(authorizeUrl);
        });

        // ================================
        //  SPOTIFY: /auth/spotify/start
        // ================================
        group.MapGet("/spotify/start", (HttpContext http, IConfiguration config) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                var frontendLogin = "http://localhost:5173/";
                return Results.Redirect(frontendLogin);
            }

            var clientId = config["OAuth:Spotify:ClientId"];
            var callbackBase = config["OAuth:Spotify:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId))
            {
                return Results.Problem("Spotify OAuth is not configured (missing ClientId).");
            }

            var state = Guid.NewGuid().ToString("N");
            PendingStates[state] = "spotify";
            SpotifyStateUserIds[state] = userId;

            var redirectUri = $"{callbackBase}/auth/spotify/callback";

            var query = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["response_type"] = "code",
                ["redirect_uri"] = redirectUri,
                ["scope"] = "user-read-recently-played user-read-currently-playing user-read-playback-state",
                ["state"] = state
            };

            var authorizeUrl =
                "https://accounts.spotify.com/authorize?" +
                string.Join("&", query.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value ?? "")}"));

            return Results.Redirect(authorizeUrl);
        });

        // ================================
        //  STRAVA: /auth/strava/start
        // ================================
        group.MapGet("/strava/start", (HttpContext http, IConfiguration config) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                var frontendLogin = "http://localhost:5173/";
                return Results.Redirect(frontendLogin);
            }

            var clientId = config["OAuth:Strava:ClientId"];
            var callbackBase = config["OAuth:Strava:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId))
            {
                return Results.Problem("Strava OAuth is not configured (missing ClientId).");
            }

            var state = Guid.NewGuid().ToString("N");
            PendingStates[state] = "strava";
            StravaStateUserIds[state] = userId;

            var redirectUri = $"{callbackBase}/auth/strava/callback";

            var query = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["redirect_uri"] = redirectUri,
                ["response_type"] = "code",
                ["approval_prompt"] = "auto",
                ["scope"] = "read,activity:read",
                ["state"] = state
            };

            var authorizeUrl =
                "https://www.strava.com/oauth/authorize?" +
                string.Join("&", query.Select(kvp => $"{kvp.Key}={Uri.EscapeDataString(kvp.Value ?? "")}"));

            return Results.Redirect(authorizeUrl);
        });

        // ================================
        //  GITHUB: /auth/github/callback
        //  Now supports:
        //   - linking to an existing Google user (Connections page)
        //   - OR standalone login if started with no pt_user_id
        // ================================
        group.MapGet("/github/callback", async (
            string code,
            string state,
            HttpContext httpContext,
            IConfiguration config,
            AppDbContext db,
            IHttpClientFactory httpClientFactory) =>
        {
            if (!PendingStates.TryRemove(state, out var provider) || provider != "github")
            {
                return Results.Problem("Invalid or expired OAuth state.");
            }

            // *** See if this OAuth flow was started while a user was already logged in
            GitHubStateUserIds.TryRemove(state, out var linkedUserId);

            var clientId = config["OAuth:GitHub:ClientId"];
            var clientSecret = config["OAuth:GitHub:ClientSecret"];
            var callbackBase = config["OAuth:GitHub:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                return Results.Problem("GitHub OAuth is not configured (missing ClientId or ClientSecret).");
            }

            var redirectUri = $"{callbackBase}/auth/github/callback";

            var http = httpClientFactory.CreateClient();

            // 1) Exchange code for access token
            var payload = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["code"] = code,
                ["redirect_uri"] = redirectUri
            };

            var tokenRequest = new HttpRequestMessage(
                HttpMethod.Post,
                "https://github.com/login/oauth/access_token")
            {
                Content = new FormUrlEncodedContent(payload!)
            };
            tokenRequest.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));

            var tokenResponse = await http.SendAsync(tokenRequest);
            var json = await tokenResponse.Content.ReadAsStringAsync();

            if (!tokenResponse.IsSuccessStatusCode)
            {
                return Results.Problem(
                    $"Failed to exchange code for access token. Status: {(int)tokenResponse.StatusCode}. Response: {json}");
            }

            JsonDocument tokenDoc;
            try
            {
                tokenDoc = JsonDocument.Parse(json);
            }
            catch
            {
                return Results.Problem(
                    $"Unexpected response from GitHub token endpoint (could not parse JSON). Raw response: {json}");
            }

            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var tokenElement))
            {
                return Results.Problem(
                    $"GitHub did not return an 'access_token'. Raw response: {json}");
            }

            var accessToken = tokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return Results.Problem(
                    $"GitHub returned an empty access_token. Raw response: {json}");
            }

            // 2) Get GitHub user profile
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PersonalTimelineApp/1.0");

            using var userResp = await http.GetAsync("https://api.github.com/user");
            if (!userResp.IsSuccessStatusCode)
            {
                return Results.Problem("Failed to fetch GitHub user profile.");
            }

            var userJson = await userResp.Content.ReadAsStringAsync();
            using var userDoc = JsonDocument.Parse(userJson);
            var root = userDoc.RootElement;

            var githubId = root.GetProperty("id").GetInt64().ToString();
            var login = root.GetProperty("login").GetString() ?? "github-user";
            var avatarUrl = root.TryGetProperty("avatar_url", out var avatarProp)
                ? avatarProp.GetString()
                : null;

            // ============================
            // CASE 1: Linking to existing logged-in user (Connections page)
            // ============================
            if (linkedUserId > 0)
            {
                var existingUser = await db.Users.FindAsync(linkedUserId);
                if (existingUser is null)
                {
                    return Results.Problem("No local user found to attach GitHub account.");
                }

                var conn = await db.ApiConnections
                    .FirstOrDefaultAsync(c => c.UserId == linkedUserId && c.Provider == "github");

                if (conn is null)
                {
                    conn = new ApiConnection
                    {
                        UserId = linkedUserId,
                        Provider = "github",
                        IsActive = true,
                        AccessToken = accessToken,
                        ConnectedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    db.ApiConnections.Add(conn);
                }
                else
                {
                    conn.IsActive = true;
                    conn.AccessToken = accessToken;
                    conn.ConnectedAt ??= DateTime.UtcNow;
                }

                // Log "Connected GitHub" once
                var alreadyLogged = await db.TimelineEntries
                    .AnyAsync(e =>
                        e.UserId == linkedUserId &&
                        e.SourceApi == "github" &&
                        e.Title == "Connected GitHub");

                if (!alreadyLogged)
                {
                    db.TimelineEntries.Add(new TimelineEntry
                    {
                        UserId = linkedUserId,
                        Title = "Connected GitHub",
                        Description = "Linked your GitHub account to Personal Timeline.",
                        EventDate = DateTime.UtcNow,
                        EntryType = "Activity",
                        Category = "General",
                        SourceApi = "github",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                // *** NEW: pull ONE recent repo and add as a "recent project"
                await SyncGithubRecentAsync(db, http, linkedUserId, login);

                await db.SaveChangesAsync();

                var frontendUrlLinked = "http://localhost:5173/connections";
                return Results.Redirect(frontendUrlLinked);
            }

            // ============================
            // CASE 2: No existing user – behave as full GitHub login (fallback)
            // ============================
            var user = await db.Users
                .FirstOrDefaultAsync(u =>
                    u.OAuthProvider == "github" && u.OAuthId == githubId);

            if (user is null)
            {
                user = new User
                {
                    OAuthProvider = "github",
                    OAuthId = githubId,
                    Email = $"{login}@users.noreply.github.com",
                    DisplayName = login,
                    ProfileImageUrl = avatarUrl,
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                };

                db.Users.Add(user);
            }
            else
            {
                user.LastLoginAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
            var newUserId = user.Id;

            httpContext.Response.Cookies.Append(
                "pt_user_id",
                newUserId.ToString(),
                new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = false
                });

            var existing = await db.ApiConnections
                .FirstOrDefaultAsync(c => c.UserId == newUserId && c.Provider == "github");

            if (existing is null)
            {
                existing = new ApiConnection
                {
                    UserId = newUserId,
                    Provider = "github",
                    IsActive = true,
                    AccessToken = accessToken,
                    ConnectedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                db.ApiConnections.Add(existing);
            }
            else
            {
                existing.IsActive = true;
                existing.AccessToken = accessToken;
                existing.ConnectedAt ??= DateTime.UtcNow;
            }

            // Connected entry + recent project for the GitHub-login user as well
            var alreadyLoggedLogin = await db.TimelineEntries
                .AnyAsync(e =>
                    e.UserId == newUserId &&
                    e.SourceApi == "github" &&
                    e.Title == "Connected GitHub");

            if (!alreadyLoggedLogin)
            {
                db.TimelineEntries.Add(new TimelineEntry
                {
                    UserId = newUserId,
                    Title = "Connected GitHub",
                    Description = "Linked your GitHub account to Personal Timeline.",
                    EventDate = DateTime.UtcNow,
                    EntryType = "Activity",
                    Category = "General",
                    SourceApi = "github",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            await SyncGithubRecentAsync(db, http, newUserId, login);

            await db.SaveChangesAsync();

            var frontendUrl = "http://localhost:5173/";
            return Results.Redirect(frontendUrl);
        });

        // ================================
        //  SPOTIFY: /auth/spotify/callback
        // ================================
        group.MapGet("/spotify/callback", async (
            string code,
            string state,
            HttpContext httpContext,
            IConfiguration config,
            AppDbContext db,
            IHttpClientFactory httpClientFactory) =>
        {
            if (!PendingStates.TryRemove(state, out var provider) || provider != "spotify")
            {
                return Results.Problem("Invalid or expired OAuth state.");
            }

            if (!SpotifyStateUserIds.TryRemove(state, out var userId))
            {
                return Results.Problem("No logged-in user to attach Spotify to.");
            }

            var clientId = config["OAuth:Spotify:ClientId"];
            var clientSecret = config["OAuth:Spotify:ClientSecret"];
            var callbackBase = config["OAuth:Spotify:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                return Results.Problem("Spotify OAuth is not configured (missing ClientId or ClientSecret).");
            }

            var redirectUri = $"{callbackBase}/auth/spotify/callback";

            var http = httpClientFactory.CreateClient();

            // 1) Exchange code for tokens
            var payload = new Dictionary<string, string?>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = redirectUri
            };

            var tokenRequest = new HttpRequestMessage(
                HttpMethod.Post,
                "https://accounts.spotify.com/api/token")
            {
                Content = new FormUrlEncodedContent(payload!)
            };

            var basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));
            tokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicAuth);

            var tokenResponse = await http.SendAsync(tokenRequest);
            var json = await tokenResponse.Content.ReadAsStringAsync();

            if (!tokenResponse.IsSuccessStatusCode)
            {
                return Results.Problem(
                    $"Failed to exchange code for Spotify tokens. Status: {(int)tokenResponse.StatusCode}. Response: {json}");
            }

            JsonDocument tokenDoc;
            try
            {
                tokenDoc = JsonDocument.Parse(json);
            }
            catch
            {
                return Results.Problem(
                    $"Unexpected response from Spotify token endpoint (could not parse JSON). Raw response: {json}");
            }

            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var tokenElement))
            {
                return Results.Problem(
                    $"Spotify did not return an 'access_token'. Raw response: {json}");
            }

            var accessToken = tokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return Results.Problem(
                    $"Spotify returned an empty access_token. Raw response: {json}");
            }

            // 🔹 NEW: read expires_in and refresh_token
            int? expiresInSeconds = null;
            if (tokenDoc.RootElement.TryGetProperty("expires_in", out var expElem) &&
                expElem.TryGetInt32(out var seconds))
            {
                expiresInSeconds = seconds;
            }

            string? refreshToken = null;
            if (tokenDoc.RootElement.TryGetProperty("refresh_token", out var refreshElem))
            {
                refreshToken = refreshElem.GetString();
            }

            var conn = await db.ApiConnections
                .FirstOrDefaultAsync(c => c.UserId == userId && c.Provider == "spotify");

            if (conn is null)
            {
                conn = new ApiConnection
                {
                    UserId = userId,
                    Provider = "spotify",
                    IsActive = true,
                    AccessToken = accessToken,
                    RefreshToken = refreshToken,
                    ConnectedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };

                if (expiresInSeconds.HasValue)
                {
                    // subtract 60s as a safety buffer
                    conn.TokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresInSeconds.Value - 60);
                }

                db.ApiConnections.Add(conn);
            }
            else
            {
                conn.IsActive = true;
                conn.AccessToken = accessToken;

                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    conn.RefreshToken = refreshToken;
                }

                conn.ConnectedAt ??= DateTime.UtcNow;

                if (expiresInSeconds.HasValue)
                {
                    conn.TokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresInSeconds.Value - 60);
                }
            }

            await db.SaveChangesAsync();

            // we ignore the bool result here – it's mainly for logging
            await SyncSpotifyRecentAsync(db, http, userId, accessToken);

            var frontendUrl = "http://localhost:5173/connections";
            return Results.Redirect(frontendUrl);

        });

        // ================================
        //  STRAVA: /auth/strava/callback
        // ================================
        group.MapGet("/strava/callback", async (
            string code,
            string state,
            HttpContext httpContext,
            IConfiguration config,
            AppDbContext db,
            IHttpClientFactory httpClientFactory) =>
        {
            if (!PendingStates.TryRemove(state, out var provider) || provider != "strava")
            {
                return Results.Problem("Invalid or expired OAuth state.");
            }

            if (!StravaStateUserIds.TryRemove(state, out var userId))
            {
                return Results.Problem("No logged-in user to attach Strava to.");
            }

            var clientId = config["OAuth:Strava:ClientId"];
            var clientSecret = config["OAuth:Strava:ClientSecret"];
            var callbackBase = config["OAuth:Strava:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                return Results.Problem("Strava OAuth is not configured (missing ClientId or ClientSecret).");
            }

            var redirectUri = $"{callbackBase}/auth/strava/callback";

            var http = httpClientFactory.CreateClient();

            // 1) Exchange code for tokens
            var payload = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["code"] = code,
                ["grant_type"] = "authorization_code"
            };

            var tokenResponse = await http.PostAsync(
                "https://www.strava.com/api/v3/oauth/token",
                new FormUrlEncodedContent(payload!));

            var json = await tokenResponse.Content.ReadAsStringAsync();

            if (!tokenResponse.IsSuccessStatusCode)
            {
                return Results.Problem(
                    $"Failed to exchange code for Strava tokens. Status: {(int)tokenResponse.StatusCode}. Response: {json}");
            }

            JsonDocument tokenDoc;
            try
            {
                tokenDoc = JsonDocument.Parse(json);
            }
            catch
            {
                return Results.Problem(
                    $"Unexpected response from Strava token endpoint (could not parse JSON). Raw response: {json}");
            }

            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var tokenElement))
            {
                return Results.Problem(
                    $"Strava did not return an 'access_token'. Raw response: {json}");
            }

            var accessToken = tokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return Results.Problem(
                    $"Strava returned an empty access_token. Raw response: {json}");
            }

            var conn = await db.ApiConnections
                .FirstOrDefaultAsync(c => c.UserId == userId && c.Provider == "strava");

            if (conn is null)
            {
                conn = new ApiConnection
                {
                    UserId = userId,
                    Provider = "strava",
                    IsActive = true,
                    AccessToken = accessToken,
                    ConnectedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                db.ApiConnections.Add(conn);
            }
            else
            {
                conn.IsActive = true;
                conn.AccessToken = accessToken;
                conn.ConnectedAt ??= DateTime.UtcNow;
            }

            await db.SaveChangesAsync();

            await SyncStravaRecentAsync(db, http, userId, accessToken);

            var frontendUrl = "http://localhost:5173/connections";
            return Results.Redirect(frontendUrl);
        });

        // ================================
        //  GOOGLE: /auth/google/callback
        // ================================
        group.MapGet("/google/callback", async (
            string code,
            string state,
            HttpContext httpContext,
            IConfiguration config,
            AppDbContext db,
            IHttpClientFactory httpClientFactory) =>
        {
            if (!PendingStates.TryRemove(state, out var provider) || provider != "google")
            {
                return Results.Problem("Invalid or expired OAuth state.");
            }

            var clientId = config["OAuth:Google:ClientId"];
            var clientSecret = config["OAuth:Google:ClientSecret"];
            var callbackBase = config["OAuth:Google:CallbackBaseUrl"] ?? "http://localhost:5104";

            if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            {
                return Results.Problem("Google OAuth is not configured (missing ClientId or ClientSecret).");
            }

            var redirectUri = $"{callbackBase}/auth/google/callback";

            var http = httpClientFactory.CreateClient();

            // 1) Exchange code for tokens
            var payload = new Dictionary<string, string?>
            {
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["code"] = code,
                ["grant_type"] = "authorization_code",
                ["redirect_uri"] = redirectUri
            };

            var tokenResponse = await http.PostAsync(
                "https://oauth2.googleapis.com/token",
                new FormUrlEncodedContent(payload!));

            var json = await tokenResponse.Content.ReadAsStringAsync();

            if (!tokenResponse.IsSuccessStatusCode)
            {
                return Results.Problem(
                    $"Failed to exchange code for Google tokens. Status: {(int)tokenResponse.StatusCode}. Response: {json}");
            }

            JsonDocument tokenDoc;
            try
            {
                tokenDoc = JsonDocument.Parse(json);
            }
            catch
            {
                return Results.Problem(
                    $"Unexpected response from Google token endpoint (could not parse JSON). Raw response: {json}");
            }

            if (!tokenDoc.RootElement.TryGetProperty("access_token", out var tokenElement))
            {
                return Results.Problem(
                    $"Google did not return an 'access_token'. Raw response: {json}");
            }

            var accessToken = tokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return Results.Problem(
                    $"Google returned an empty access_token. Raw response: {json}");
            }

            // 2) Fetch userinfo
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var userResp = await http.GetAsync("https://openidconnect.googleapis.com/v1/userinfo");
            if (!userResp.IsSuccessStatusCode)
            {
                return Results.Problem("Failed to fetch Google user profile.");
            }

            var userJson = await userResp.Content.ReadAsStringAsync();
            using var userDoc = JsonDocument.Parse(userJson);
            var root = userDoc.RootElement;

            var googleId = root.GetProperty("sub").GetString() ?? "";
            var email = root.TryGetProperty("email", out var emailProp)
                ? emailProp.GetString()
                : null;
            var name = root.TryGetProperty("name", out var nameProp)
                ? nameProp.GetString()
                : email ?? "google-user";
            var picture = root.TryGetProperty("picture", out var picProp)
                ? picProp.GetString()
                : null;

            var user = await db.Users
                .FirstOrDefaultAsync(u =>
                    u.OAuthProvider == "google" && u.OAuthId == googleId);

            if (user is null)
            {
                user = new User
                {
                    OAuthProvider = "google",
                    OAuthId = googleId,
                    Email = email ?? $"{googleId}@users.noreply.google.com",
                    DisplayName = name ?? "Google User",
                    ProfileImageUrl = picture,
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                };

                db.Users.Add(user);
            }
            else
            {
                user.LastLoginAt = DateTime.UtcNow;
                if (!string.IsNullOrEmpty(name)) user.DisplayName = name;
                if (!string.IsNullOrEmpty(picture)) user.ProfileImageUrl = picture;
                if (!string.IsNullOrEmpty(email)) user.Email = email;
            }

            await db.SaveChangesAsync();
            var userId = user.Id;

            httpContext.Response.Cookies.Append(
                "pt_user_id",
                userId.ToString(),
                new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = false
                });

            var alreadyLogged = await db.TimelineEntries
                .AnyAsync(e =>
                    e.UserId == userId &&
                    e.SourceApi == "google" &&
                    e.Title == "Signed in with Google");

            if (!alreadyLogged)
            {
                db.TimelineEntries.Add(new TimelineEntry
                {
                    UserId = userId,
                    Title = "Signed in with Google",
                    Description = "Signed in to Personal Timeline using your Google account.",
                    EventDate = DateTime.UtcNow,
                    EntryType = "Activity",
                    Category = "General",
                    SourceApi = "google",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });

                await db.SaveChangesAsync();
            }

            var frontendUrl = "http://localhost:5173/";
            return Results.Redirect(frontendUrl);
        });

        return routes;
    }

    // Helper for Spotify: pull recently played and insert TimelineEntries
 // Helper for Spotify: pull "now playing" if available, otherwise most recent played.
// Returns true if we successfully wrote an entry, false if nothing usable.
internal static async Task<bool> SyncSpotifyRecentAsync(
    AppDbContext db,
    HttpClient http,
    int userId,
    string accessToken)
{
    http.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", accessToken);

    // =========================
    // 1) Try CURRENTLY PLAYING
    // =========================
    var currentResp = await http.GetAsync("https://api.spotify.com/v1/me/player/currently-playing");

    if (currentResp.StatusCode == HttpStatusCode.OK)
    {
        var currentJson = await currentResp.Content.ReadAsStringAsync();
        using var currentDoc = JsonDocument.Parse(currentJson);
        var root = currentDoc.RootElement;

        if (root.TryGetProperty("item", out var item) &&
            item.ValueKind == JsonValueKind.Object)
        {
            var track = item;

            var name = track.TryGetProperty("name", out var nameProp)
                ? nameProp.GetString() ?? "Unknown track"
                : "Unknown track";

            string artist = "Unknown artist";
            if (track.TryGetProperty("artists", out var artistsElem) &&
                artistsElem.ValueKind == JsonValueKind.Array)
            {
                var firstArtist = artistsElem.EnumerateArray().FirstOrDefault();
                if (firstArtist.ValueKind == JsonValueKind.Object &&
                    firstArtist.TryGetProperty("name", out var artistNameProp))
                {
                    artist = artistNameProp.GetString() ?? artist;
                }
            }

            // 🔹 Track id + Spotify URL for "View on Spotify"
            string? trackId = null;
            if (track.TryGetProperty("id", out var idProp))
            {
                trackId = idProp.GetString();
            }

            string? trackUrl = null;
            if (track.TryGetProperty("external_urls", out var extUrls) &&
                extUrls.ValueKind == JsonValueKind.Object &&
                extUrls.TryGetProperty("spotify", out var urlProp))
            {
                trackUrl = urlProp.GetString();
            }

            // Spotify gives a 'timestamp' (ms since epoch) on this endpoint.
            DateTime playedAt = DateTime.UtcNow;
            if (root.TryGetProperty("timestamp", out var tsProp) &&
                tsProp.TryGetInt64(out var tsMs))
            {
                playedAt = DateTimeOffset.FromUnixTimeMilliseconds(tsMs).UtcDateTime;
            }

            // Clear old Spotify entries so we only keep the most recent snapshot
            var oldSpotify = await db.TimelineEntries
                .Where(e => e.UserId == userId && e.SourceApi == "spotify")
                .ToListAsync();

            if (oldSpotify.Count > 0)
            {
                db.TimelineEntries.RemoveRange(oldSpotify);
            }

            db.TimelineEntries.Add(new TimelineEntry
            {
                UserId      = userId,
                Title       = $"Spotify: {name}",
                Description = $"You listened to '{name}' by {artist}.",
                EventDate   = playedAt,
                EntryType   = "Media",
                Category    = "Music",
                SourceApi   = "spotify",
                ExternalId  = trackId,
                ExternalUrl = trackUrl,
                CreatedAt   = DateTime.UtcNow,
                UpdatedAt   = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            Console.WriteLine($"[SpotifySync] Used CURRENTLY PLAYING: {name} by {artist} at {playedAt:o}");
            return true;
        }
    }
    else if (currentResp.StatusCode != HttpStatusCode.NoContent)
    {
        // 204 = "no content" (nothing is currently playing) → ignore silently
        Console.WriteLine($"[SpotifySync] currently-playing returned {(int)currentResp.StatusCode}");
    }

    // ==========================================
    // 2) Fallback: /me/player/recently-played
    // ==========================================
    var resp = await http.GetAsync("https://api.spotify.com/v1/me/player/recently-played?limit=10");
    if (!resp.IsSuccessStatusCode)
    {
        Console.WriteLine($"[SpotifySync] recently-played failed with status {(int)resp.StatusCode}");
        return false;
    }

    var json = await resp.Content.ReadAsStringAsync();
    using var doc = JsonDocument.Parse(json);

    if (!doc.RootElement.TryGetProperty("items", out var items) ||
        items.ValueKind != JsonValueKind.Array)
    {
        Console.WriteLine("[SpotifySync] No 'items' array in recently-played response.");
        return false;
    }

    // Pick the newest played_at item explicitly
    JsonElement? newestItem = null;
    DateTime newestPlayedAt = DateTime.MinValue;

    foreach (var item in items.EnumerateArray())
    {
        if (item.ValueKind != JsonValueKind.Object) continue;
        if (!item.TryGetProperty("played_at", out var playedAtProp)) continue;

        var playedAtStr = playedAtProp.GetString();
        if (string.IsNullOrWhiteSpace(playedAtStr)) continue;

        if (!DateTime.TryParse(playedAtStr, out var parsed)) continue;

        var playedAt = parsed.ToUniversalTime();
        if (playedAt > newestPlayedAt)
        {
            newestPlayedAt = playedAt;
            newestItem     = item;
        }
    }

    if (newestItem is null)
    {
        Console.WriteLine("[SpotifySync] Could not find any item with valid played_at.");
        return false;
    }

    var first = newestItem.Value;

    if (!first.TryGetProperty("track", out var track2))
    {
        Console.WriteLine("[SpotifySync] Selected recently-played item has no track.");
        return false;
    }

    var name2 = track2.TryGetProperty("name", out var nameProp2)
        ? nameProp2.GetString() ?? "Unknown track"
        : "Unknown track";

    string artist2 = "Unknown artist";
    if (track2.TryGetProperty("artists", out var artistsElem2) &&
        artistsElem2.ValueKind == JsonValueKind.Array)
    {
        var firstArtist = artistsElem2.EnumerateArray().FirstOrDefault();
        if (firstArtist.ValueKind == JsonValueKind.Object &&
            firstArtist.TryGetProperty("name", out var artistNameProp2))
        {
            artist2 = artistNameProp2.GetString() ?? artist2;
        }
    }

    // 🔹 Track id + Spotify URL for the fallback case too
    string? trackId2 = null;
    if (track2.TryGetProperty("id", out var idProp2))
    {
        trackId2 = idProp2.GetString();
    }

    string? trackUrl2 = null;
    if (track2.TryGetProperty("external_urls", out var extUrls2) &&
        extUrls2.ValueKind == JsonValueKind.Object &&
        extUrls2.TryGetProperty("spotify", out var urlProp2))
    {
        trackUrl2 = urlProp2.GetString();
    }

    var finalPlayedAt = newestPlayedAt == DateTime.MinValue
        ? DateTime.UtcNow
        : newestPlayedAt;

    // Clear old Spotify entries so we only keep the most recent snapshot
    var oldSpotify2 = await db.TimelineEntries
        .Where(e => e.UserId == userId && e.SourceApi == "spotify")
        .ToListAsync();

    if (oldSpotify2.Count > 0)
    {
        db.TimelineEntries.RemoveRange(oldSpotify2);
    }

    db.TimelineEntries.Add(new TimelineEntry
    {
        UserId      = userId,
        Title       = $"Spotify: {name2}",
        Description = $"You listened to '{name2}' by {artist2}.",
        EventDate   = finalPlayedAt,
        EntryType   = "Media",
        Category    = "Music",
        SourceApi   = "spotify",
        ExternalId  = trackId2,
        ExternalUrl = trackUrl2,
        CreatedAt   = DateTime.UtcNow,
        UpdatedAt   = DateTime.UtcNow
    });

    await db.SaveChangesAsync();
    Console.WriteLine($"[SpotifySync] Used RECENTLY-PLAYED: {name2} by {artist2} at {finalPlayedAt:o}");
    return true;
}


// =============================
//  SPOTIFY TOKEN REFRESH (NEW)
// =============================
internal static async Task<bool> RefreshSpotifyTokenAsync(
    AppDbContext db,
    HttpClient http,
    IConfiguration config,
    ApiConnection conn)
{
    if (string.IsNullOrWhiteSpace(conn.RefreshToken))
    {
        Console.WriteLine("[SpotifyRefresh] No refresh token stored.");
        return false;
    }

    var clientId = config["OAuth:Spotify:ClientId"];
    var clientSecret = config["OAuth:Spotify:ClientSecret"];

    if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
    {
        Console.WriteLine("[SpotifyRefresh] Missing clientId or clientSecret.");
        return false;
    }

    Console.WriteLine("[SpotifyRefresh] Refreshing Spotify access token...");

    var payload = new Dictionary<string, string?>
    {
        ["grant_type"] = "refresh_token",
        ["refresh_token"] = conn.RefreshToken!
    };

    var tokenRequest = new HttpRequestMessage(
        HttpMethod.Post,
        "https://accounts.spotify.com/api/token")
    {
        Content = new FormUrlEncodedContent(payload!)
    };

    var basicAuth = Convert.ToBase64String(
        System.Text.Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}")
    );

    tokenRequest.Headers.Authorization =
        new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", basicAuth);

    var response = await http.SendAsync(tokenRequest);
    var json = await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"[SpotifyRefresh] Failed: {json}");
        return false;
    }

    using var doc = JsonDocument.Parse(json);

    // Extract access_token
    if (!doc.RootElement.TryGetProperty("access_token", out var accessProp))
    {
        Console.WriteLine("[SpotifyRefresh] No access_token returned.");
        return false;
    }

    conn.AccessToken = accessProp.GetString()!;

    // Extract new expires_in
    if (doc.RootElement.TryGetProperty("expires_in", out var expProp) &&
        expProp.TryGetInt32(out var seconds))
    {
        conn.TokenExpiresAt = DateTime.UtcNow.AddSeconds(seconds - 60); // minus 1 min buffer
    }

    // Maybe Spotify returned a new refresh token
    if (doc.RootElement.TryGetProperty("refresh_token", out var refProp))
    {
        conn.RefreshToken = refProp.GetString();
    }

    await db.SaveChangesAsync();
    Console.WriteLine("[SpotifyRefresh] Token refreshed successfully.");
    return true;
}



    // Helper for Strava: pull most recent activity and insert ONE TimelineEntry

    // Helper for Strava: pull most recent activity and insert ONE TimelineEntry
    
    internal static async Task SyncStravaRecentAsync(
        AppDbContext db,
        HttpClient http,
        int userId,
        string accessToken)
    {
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        var resp = await http.GetAsync("https://www.strava.com/api/v3/athlete/activities?per_page=1&page=1");
        if (!resp.IsSuccessStatusCode)
        {
            Console.WriteLine($"[StravaSync] activities failed with {(int)resp.StatusCode}");
            return;
        }

        var json = await resp.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            Console.WriteLine("[StravaSync] root is not an array.");
            return;
        }

        var activity = doc.RootElement.EnumerateArray().FirstOrDefault();
        if (activity.ValueKind != JsonValueKind.Object)
        {
            Console.WriteLine("[StravaSync] first activity is not an object.");
            return;
        }

        var name = activity.TryGetProperty("name", out var nameProp)
            ? nameProp.GetString() ?? "Strava activity"
            : "Strava activity";

        var sportType = activity.TryGetProperty("sport_type", out var sportProp)
            ? sportProp.GetString() ?? "Workout"
            : "Workout";

        double? distanceKm = null;
        if (activity.TryGetProperty("distance", out var distProp) &&
            distProp.TryGetDouble(out var distMeters))
        {
            distanceKm = distMeters / 1000.0;
        }

        // Activity id + link (handle number OR string safely)
        string? activityIdRaw = null;
        if (activity.TryGetProperty("id", out var idProp))
        {
            if (idProp.ValueKind == JsonValueKind.Number && idProp.TryGetInt64(out var idLong))
            {
                activityIdRaw = idLong.ToString();
            }
            else
            {
                activityIdRaw = idProp.GetRawText().Trim('"', ' ');
            }
        }

        var activityUrl = !string.IsNullOrWhiteSpace(activityIdRaw)
            ? $"https://www.strava.com/activities/{activityIdRaw}"
            : null;

        DateTime startDate = DateTime.UtcNow;
        if (activity.TryGetProperty("start_date", out var startProp) &&
            DateTime.TryParse(startProp.GetString(), out var parsed))
        {
            startDate = parsed.ToUniversalTime();
        }

        var descBuilder = new StringBuilder();
        descBuilder.Append($"You recorded a {sportType.ToLowerInvariant()} on Strava.");
        if (distanceKm.HasValue)
        {
            descBuilder.Append($" Distance: {distanceKm.Value:F1} km.");
        }

        // Clear old Strava entries, keep only latest snapshot
        var oldStrava = await db.TimelineEntries
            .Where(e => e.UserId == userId && e.SourceApi == "strava")
            .ToListAsync();

        if (oldStrava.Count > 0)
        {
            db.TimelineEntries.RemoveRange(oldStrava);
        }

        db.TimelineEntries.Add(new TimelineEntry
        {
            UserId      = userId,
            Title       = $"Strava: {name}",
            Description = descBuilder.ToString(),
            EventDate   = startDate,
            EntryType   = "Health",
            Category    = "Fitness",
            SourceApi   = "strava",
            ExternalId  = activityIdRaw,
            ExternalUrl = activityUrl,   // 👈 drives “View on Strava” in UI
            CreatedAt   = DateTime.UtcNow,
            UpdatedAt   = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        Console.WriteLine($"[StravaSync] Stored activity {name} (id={activityIdRaw}) url={activityUrl}");
    }

    // *** NEW: GitHub helper – pull ONE most recently pushed repo
    internal static async Task SyncGithubRecentAsync(
    AppDbContext db,
    HttpClient http,
    int userId,
    string githubLogin)
{
    var resp = await http.GetAsync("https://api.github.com/user/repos?sort=pushed&per_page=1");
    if (!resp.IsSuccessStatusCode)
    {
        return;
    }

    var json = await resp.Content.ReadAsStringAsync();
    using var doc = JsonDocument.Parse(json);

    if (doc.RootElement.ValueKind != JsonValueKind.Array)
    {
        return;
    }

    var repo = doc.RootElement.EnumerateArray().FirstOrDefault();
    if (repo.ValueKind != JsonValueKind.Object)
    {
        return;
    }

    var name = repo.TryGetProperty("name", out var nameProp)
        ? nameProp.GetString() ?? "GitHub repo"
        : "GitHub repo";

    var htmlUrl = repo.TryGetProperty("html_url", out var urlProp)
        ? urlProp.GetString()
        : null;

    string? repoId = null;
    if (repo.TryGetProperty("id", out var idProp))
    {
        repoId = idProp.GetInt64().ToString();
    }

    DateTime pushedAt = DateTime.UtcNow;
    if (repo.TryGetProperty("pushed_at", out var pushedProp) &&
        DateTime.TryParse(pushedProp.GetString(), out var parsed))
    {
        pushedAt = parsed.ToUniversalTime();
    }

    var description = new StringBuilder();
    description.Append($"Most recent GitHub project for {githubLogin}: {name}.");
    description.Append($" Last pushed at {pushedAt:d}.");
    if (!string.IsNullOrEmpty(htmlUrl))
    {
        description.Append($" Repo: {htmlUrl}");
    }

    var oldGithub = await db.TimelineEntries
        .Where(e => e.UserId == userId && e.SourceApi == "github" && e.Title.StartsWith("GitHub:"))
        .ToListAsync();

    if (oldGithub.Count > 0)
    {
        db.TimelineEntries.RemoveRange(oldGithub);
    }

    db.TimelineEntries.Add(new TimelineEntry
    {
        UserId = userId,
        Title = $"GitHub: {name}",
        Description = description.ToString(),
        EventDate = pushedAt,
        EntryType = "Activity",
        Category = "Projects",
        SourceApi = "github",
        ExternalId = repoId,
        ExternalUrl = htmlUrl,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    });

    await db.SaveChangesAsync();
}

}


