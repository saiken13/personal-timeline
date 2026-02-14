// using directives
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalTimelineApi.Data;
using PersonalTimelineApi.Models;

namespace PersonalTimelineApi.Endpoints;

public static class TimelineEndpoints
{
    public static IEndpointRouteBuilder MapTimelineEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/timeline");

        // =======================================
        // GET /api/timeline
        // =======================================
        group.MapGet("/", async (HttpContext http, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var entries = await db.TimelineEntries
                .Where(e => e.UserId == userId)
                .OrderByDescending(e => e.EventDate)
                .ToListAsync();

            return Results.Ok(entries);
        });

        // =======================================
        // GET /api/timeline/{id}
        // =======================================
        group.MapGet("/{id:int}", async (int id, HttpContext http, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var entry = await db.TimelineEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            return entry is null ? Results.NotFound() : Results.Ok(entry);
        });

        // =======================================
        // POST /api/timeline
        // =======================================
        group.MapPost("/", async (HttpContext http, TimelineEntry input, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            // ignore any userId from client
            input.UserId = userId;

            var now = DateTime.UtcNow;
            input.CreatedAt = now;
            input.UpdatedAt = now;

            db.TimelineEntries.Add(input);
            await db.SaveChangesAsync();

            return Results.Created($"/api/timeline/{input.Id}", input);
        });

        // =======================================
        // PUT /api/timeline/{id}
        // =======================================
        group.MapPut("/{id:int}", async (int id, HttpContext http, TimelineEntry updates, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var entry = await db.TimelineEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            if (entry is null)
            {
                return Results.NotFound();
            }

            entry.Title       = updates.Title;
            entry.Description = updates.Description;
            entry.EventDate   = updates.EventDate;
            entry.EntryType   = updates.EntryType;
            entry.Category    = updates.Category;
            entry.ImageUrl    = updates.ImageUrl;
            entry.ExternalUrl = updates.ExternalUrl;
            entry.SourceApi   = updates.SourceApi;
            entry.ExternalId  = updates.ExternalId;
            entry.Metadata    = updates.Metadata;
            entry.UpdatedAt   = DateTime.UtcNow;

            await db.SaveChangesAsync();

            return Results.Ok(entry);
        });

        // =======================================
        // DELETE /api/timeline/{id}
        // =======================================
        group.MapDelete("/{id:int}", async (int id, HttpContext http, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var entry = await db.TimelineEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            if (entry is null)
            {
                return Results.NotFound();
            }

            db.TimelineEntries.Remove(entry);
            await db.SaveChangesAsync();

            return Results.NoContent();
        });

        // =======================================
        // POST /api/timeline/upload-image
        // Accepts multipart/form-data with a single "file" field
        // =======================================
        group.MapPost("/upload-image", async (
            HttpContext http,
            IWebHostEnvironment env,
            [FromForm] IFormFile file) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out _))
            {
                return Results.Unauthorized();
            }

            if (file == null || file.Length == 0)
            {
                return Results.BadRequest(new { error = "No file uploaded." });
            }

            // ensure we have wwwroot
            var webRoot = env.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            }

            var uploadsRoot = Path.Combine(webRoot, "uploads", "timeline");
            Directory.CreateDirectory(uploadsRoot);

            var ext     = Path.GetExtension(file.FileName);
            var safeExt = string.IsNullOrWhiteSpace(ext) ? ".jpg" : ext;

            var fileName = $"{Guid.NewGuid():N}{safeExt}";
            var fullPath = Path.Combine(uploadsRoot, fileName);

            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var baseUrl  = $"{http.Request.Scheme}://{http.Request.Host}";
            var imageUrl = $"{baseUrl}/uploads/timeline/{fileName}";

            return Results.Ok(new { imageUrl });
        })
        // 🔹 We don’t want to deal with CSRF tokens for this API endpoint
        .DisableAntiforgery();

        // =======================================
        // DEV HELPER: DELETE /api/timeline/reset
        // =======================================
        group.MapDelete("/reset", async (HttpContext http, AppDbContext db) =>
        {
            if (!http.Request.Cookies.TryGetValue("pt_user_id", out var rawId) ||
                !int.TryParse(rawId, out var userId))
            {
                return Results.Unauthorized();
            }

            var entries = await db.TimelineEntries
                .Where(e => e.UserId == userId)
                .ToListAsync();

            if (entries.Count == 0)
            {
                return Results.NoContent();
            }

            db.TimelineEntries.RemoveRange(entries);
            await db.SaveChangesAsync();

            return Results.Ok(new { cleared = entries.Count });
        });

        return app;
    }
}
