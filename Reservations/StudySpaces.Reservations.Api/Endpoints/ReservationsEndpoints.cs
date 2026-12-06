using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Functional;
using StudySpaces.Reservations.Api.Mapping;
using StudySpaces.Reservations.Api.Models;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Events;
using StudySpaces.Reservations.Domain.Workflows;

namespace StudySpaces.Reservations.Api.Endpoints;



public static class ReservationsEndpoints
{
    public static IEndpointRouteBuilder MapReservations(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/reservations").WithTags("Reservations");

        group.MapPost("/", CreateAsync)
            .WithName("CreateReservation")
            .WithSummary("Creează o rezervare (workflow-ul \"Creează rezervarea\").");

        return app;
    }

    private static async Task<Results<Created<ReservationResponse>, ValidationProblem, ProblemHttpResult>> CreateAsync(
        CreateReservationRequest request,
        CreateReservationWorkflow workflow,
        CancellationToken cancellationToken)
    {
        Result<ReservationCreated, CreateReservationError> result =
            await workflow.ExecuteAsync(request.ToCommand(), cancellationToken);

        return result.Match<Results<Created<ReservationResponse>, ValidationProblem, ProblemHttpResult>>(
            created => TypedResults.Created($"/reservations/{created.Id}", created.ToResponse()),
            error => error.ToHttpResult());
    }
}
