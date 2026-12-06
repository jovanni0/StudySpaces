using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Contracts;
using StudySpaces.Events;
using StudySpaces.Functional;
using StudySpaces.Reservations.Api.Mapping;
using StudySpaces.Reservations.Api.Models;
using StudySpaces.Reservations.Data.Queries;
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

        group.MapGet("/{reservationId:guid}", GetByIdAsync)
            .WithName("GetReservation")
            .WithSummary("O rezervare după identificator.");

        group.MapGet("/", GetByStudentAsync)
            .WithName("GetStudentReservations")
            .WithSummary("Rezervările unui student, cele mai noi primele.");

        return app;
    }


    private static async Task<Results<Created<ReservationResponse>, ValidationProblem, ProblemHttpResult>> CreateAsync(
        CreateReservationRequest request,
        CreateReservationWorkflow workflow,
        IEventSender events,
        CancellationToken cancellationToken)
    {
        Result<ReservationCreated, CreateReservationError> result =
            await workflow.ExecuteAsync(request.ToCommand(), cancellationToken);

        return await result.Match<Task<Results<Created<ReservationResponse>, ValidationProblem, ProblemHttpResult>>>(
            async created =>
            {
                await events.SendAsync(Topics.Reservations, created.ToIntegrationEvent(), cancellationToken);
                return TypedResults.Created($"/reservations/{created.Id}", created.ToResponse());
            },
            error => Task.FromResult(error.ToHttpResult()));
    }


    private static async Task<Results<Ok<ReservationRow>, NotFound>> GetByIdAsync(
        Guid reservationId,
        IReservationsQuery query,
        CancellationToken cancellationToken
    )
    {
        return await query.GetByIdAsync(reservationId, cancellationToken) is ReservationRow row
            ? TypedResults.Ok(row)
            : TypedResults.NotFound();
    }


    private static async Task<Ok<IReadOnlyList<ReservationRow>>> GetByStudentAsync(
        string studentId, IReservationsQuery query,
        CancellationToken cancellationToken
    )
    {
        return TypedResults.Ok(await query.GetByStudentAsync(studentId, cancellationToken));
    }
}
