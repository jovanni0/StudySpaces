using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Functional;
using StudySpaces.Reservations.Data.Queries;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Endpoints;



public static class SpacesEndpoints
{
    public static IEndpointRouteBuilder MapSpaces(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/spaces").WithTags("Spaces");

        group.MapGet("/available", GetAvailableAsync)
            .WithName("GetAvailableSpaces")
            .WithSummary("Spațiile libere într-un interval, filtrate după capacitate și dotări.");

        return app;
    }

    private static async Task<Results<Ok<IReadOnlyList<AvailableSpaceRow>>, ValidationProblem>> GetAvailableAsync(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int? participants,
        string[]? equipment,
        IReservationsQuery query,
        CancellationToken cancellationToken)
    {
        Result<TimeSlot, TimeSlotError> slot = TimeSlot.Create(startsAt, endsAt);

        return await slot.Match<Task<Results<Ok<IReadOnlyList<AvailableSpaceRow>>, ValidationProblem>>>(
            async valid => TypedResults.Ok(await query.GetAvailableSpacesAsync(
                valid.StartsAt, valid.EndsAt, participants, equipment ?? [], cancellationToken)),
            error => Task.FromResult<Results<Ok<IReadOnlyList<AvailableSpaceRow>>, ValidationProblem>>(
                TypedResults.ValidationProblem(
                    new Dictionary<string, string[]> { ["timeSlot"] = [error.GetType().Name] },
                    title: "Intervalul căutat nu este valid.")));
    }
}
