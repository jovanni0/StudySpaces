using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace StudySpaces.Hosting;

/// <summary>DOAR PENTRU DEZVOLTARE: citirea și setarea ceasului simulat al acestui API.</summary>
public static class DevClockEndpoints
{
    public static IEndpointRouteBuilder MapDevClock(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/dev/clock").WithTags("Dev: clock");

        group.MapGet("/", (AdjustableClock clock) => TypedResults.Ok(ClockState.Of(clock)))
            .WithSummary("Ora folosită acum de acest API (reală sau simulată).");

        group.MapPut("/", (SetClockRequest request, AdjustableClock clock) =>
            {
                clock.SetNow(request.Now);
                return TypedResults.Ok(ClockState.Of(clock));
            })
            .WithSummary("Setează ora simulată; ceasul continuă să curgă de acolo.");

        group.MapDelete("/", (AdjustableClock clock) =>
            {
                clock.Reset();
                return TypedResults.Ok(ClockState.Of(clock));
            })
            .WithSummary("Revine la ora reală.");

        return app;
    }
}

/// <summary>Corpul cererii PUT /dev/clock.</summary>
public sealed record SetClockRequest(DateTimeOffset Now);

/// <summary>Starea ceasului unui API.</summary>
public sealed record ClockState(DateTimeOffset Now, double OffsetMinutes, bool IsSimulated)
{
    public static ClockState Of(AdjustableClock clock) =>
        new(clock.GetUtcNow(), Math.Round(clock.Offset.TotalMinutes, 1), clock.IsSimulated);
}
