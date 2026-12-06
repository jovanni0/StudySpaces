using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Commands;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Events;
using StudySpaces.Reservations.Domain.Operations;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.Repositories;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Workflows;



public sealed class CreateReservationWorkflow(
    ISpacesRepository spacesRepository,
    IBlockedStudentsRepository blockedStudentsRepository,
    IReservationsRepository reservationsRepository,
    ReservationPolicy reservationPolicy,
    TimeProvider timeProvider
)
{
    public async Task<Result<ReservationCreated, CreateReservationError>> ExecuteAsync(CreateReservationCommand command,CancellationToken cancellationToken)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();

        IReadOnlyDictionary<SpaceId, Space> catalog = await spacesRepository.GetCatalogAsync(cancellationToken);
        IReadOnlyDictionary<StudentId, DateTimeOffset> blockedStudents = await blockedStudentsRepository.GetActiveBlocksAsync(now, cancellationToken);
        IReadOnlyList<ActiveReservation> activeReservations =
            await reservationsRepository.GetActiveAsync(now.AddDays(-1),
                now + reservationPolicy.BookingWindow + TimeSpan.FromDays(1), cancellationToken);

        Result<ReservationRequest.Created, CreateReservationError> created = Create(command, catalog, blockedStudents,
            activeReservations, reservationPolicy, ReservationId.New(), now);

        return await Task.FromResult(created)
            .Bind(reservation => SaveAsync(reservation, cancellationToken))
            .Map(reservation => reservation.ToEvent());
    }


    public static Result<ReservationRequest.Created, CreateReservationError> Create(
        CreateReservationCommand command,
        IReadOnlyDictionary<SpaceId, Space> catalog,
        IReadOnlyDictionary<StudentId, DateTimeOffset> blockedStudents,
        IReadOnlyList<ActiveReservation> activeReservations,
        ReservationPolicy policy,
        ReservationId newReservationId,
        DateTimeOffset now) =>
        new ReservationRequest.Unvalidated(
                command.StudentId, command.SpaceId, command.StartsAt, command.EndsAt,
                command.Participants, command.RequiredEquipment)
            .Validate(catalog, blockedStudents, policy, now)
            .Bind(validated => validated
                .CheckRules(activeReservations, policy)
                .MapError(violations => (CreateReservationError)new CreateReservationError.RulesViolated(violations)))
            .Bind(@checked => @checked
                .Reserve(activeReservations, newReservationId, now)
                .MapError(error => (CreateReservationError)error));


    private async Task<Result<ReservationRequest.Created, CreateReservationError>> SaveAsync(
        ReservationRequest.Created reservation, CancellationToken cancellationToken) =>
        (await reservationsRepository.TryAddAsync(reservation, cancellationToken))
        .Map(_ => reservation)
        .MapError(error => (CreateReservationError)error);
}
