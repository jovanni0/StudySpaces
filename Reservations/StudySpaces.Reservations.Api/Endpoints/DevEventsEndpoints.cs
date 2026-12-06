using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Contracts;
using StudySpaces.Contracts.Events;
using StudySpaces.Events;
using StudySpaces.Reservations.Data.Queries;

namespace StudySpaces.Reservations.Api.Endpoints;



public static class DevEventsEndpoints
{
    private static readonly TimeSpan ReminderLead = TimeSpan.FromMinutes(30);

    public static IEndpointRouteBuilder MapDevEvents(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/dev/events").WithTags("Dev: simulated events");

        group.MapPost("/approval-requested/{reservationId:guid}", ApprovalRequestedAsync);
        group.MapPost("/reservation-confirmed/{reservationId:guid}", ReservationConfirmedAsync);
        group.MapPost("/checked-in/{reservationId:guid}", CheckedInAsync);

        return app;
    }

    private static Task<Results<Accepted, NotFound>> ApprovalRequestedAsync(
        Guid reservationId, IReservationsQuery query, IEventSender events, TimeProvider clock, CancellationToken cancellationToken) =>
        SendForAsync(reservationId, query, row => events.SendAsync(
            Topics.Approvals,
            new ApprovalRequestedEvent(
                row.ReservationId.ToString(), row.StudentId, row.SpaceId, row.StartsAt, row.EndsAt,
                (int)(row.EndsAt - row.StartsAt).TotalMinutes, clock.GetUtcNow()),
            cancellationToken), cancellationToken);

    private static Task<Results<Accepted, NotFound>> ReservationConfirmedAsync(
        Guid reservationId, IReservationsQuery query, IEventSender events, TimeProvider clock, CancellationToken cancellationToken) =>
        SendForAsync(reservationId, query, row => events.SendAsync(
            Topics.Approvals,
            new ReservationConfirmedEvent(
                row.ReservationId.ToString(), row.StudentId, row.SpaceId, row.StartsAt, row.EndsAt,
                "automatic", clock.GetUtcNow(), row.StartsAt - ReminderLead),
            cancellationToken), cancellationToken);

    private static Task<Results<Accepted, NotFound>> CheckedInAsync(
        Guid reservationId, IReservationsQuery query, IEventSender events, TimeProvider clock, CancellationToken cancellationToken) =>
        SendForAsync(reservationId, query, row => events.SendAsync(
            Topics.Usage,
            new CheckedInEvent(row.ReservationId.ToString(), row.StudentId, row.SpaceId, clock.GetUtcNow(), MinutesLate: 0),
            cancellationToken), cancellationToken);

    private static async Task<Results<Accepted, NotFound>> SendForAsync(
        Guid reservationId, IReservationsQuery query, Func<ReservationRow, Task> send, CancellationToken cancellationToken)
    {
        if (await query.GetByIdAsync(reservationId, cancellationToken) is not ReservationRow row)
        {
            return TypedResults.NotFound();
        }

        await send(row);
        return TypedResults.Accepted((string?)null);
    }
}
