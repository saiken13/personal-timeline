using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;

namespace PersonalTimelineApi.Endpoints;

/// <summary>
/// Helper to opt OUT a specific minimal API endpoint from antiforgery validation.
/// </summary>
public static class AntiforgeryRouteHandlerBuilderExtensions
{
    public static RouteHandlerBuilder DisableAntiforgery(this RouteHandlerBuilder builder)
    {
        // RequireAntiforgeryTokenAttribute(false) => "this endpoint has AF metadata but validation not required"
        builder.WithMetadata(new RequireAntiforgeryTokenAttribute(required: false));
        return builder;
    }
}
