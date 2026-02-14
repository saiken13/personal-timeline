using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Antiforgery;
using PersonalTimelineApi.Data;
using PersonalTimelineApi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Connection string – SQLite file in project folder
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                      ?? "Data Source=personal-timeline.db";

// EF Core + SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// HttpClient for OAuth token calls
builder.Services.AddHttpClient();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 🔹 Antiforgery (needed because minimal APIs that accept form data add AF metadata)
builder.Services.AddAntiforgery();

// CORS so React (http://localhost:5173) can call this API
const string CorsPolicyName = "Frontend";
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: CorsPolicyName, policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Apply migrations...
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// 🔹 Swagger (no environment check)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PersonalTimeline API v1");
    c.RoutePrefix = "swagger";
});

// Static files
app.UseStaticFiles();

// CORS
app.UseCors(CorsPolicyName);

// Antiforgery
app.UseAntiforgery();

// Endpoints
app.MapTimelineEndpoints();
app.MapApiConnectionEndpoints();
app.MapAuthEndpoints();

app.Run();
