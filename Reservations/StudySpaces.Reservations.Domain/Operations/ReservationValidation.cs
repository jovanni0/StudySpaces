using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Domain.Operations;



public static class ReservationValidation
{
    extension(ReservationRequest.Unvalidated request)
    {
        public Result<ReservationRequest.Validated, CreateReservationError> Validate(
            IReadOnlyDictionary<SpaceId, Space> catalog,
            IReadOnlyDictionary<StudentId, DateTimeOffset> blockedStudents,
            ReservationPolicy policy,
            DateTimeOffset now) =>
            Result.Combine(
                    ValidateStudentId(request.StudentId),
                    ValidateSpace(request.SpaceId, catalog),
                    ValidateTimeSlot(request.StartsAt, request.EndsAt, policy.BookingWindow, now),
                    ValidateParticipants(request.Participants),
                    ValidateEquipment(request.RequiredEquipment),
                    (studentId, space, slot, participants, equipment) =>
                        new ReservationRequest.Validated(studentId, space, slot, participants, equipment))
                .MapError(errors => (CreateReservationError)new CreateReservationError.Validation(errors))
                .Bind(validated => EnsureNotBlocked(validated, blockedStudents, now));
    }


    private static Result<StudentId, ValidationError> ValidateStudentId(string? raw)
    {
        return StudentId.Create(raw)
            .MapError(error => (ValidationError)new ValidationError.InvalidStudentId(error.Raw));
    }


    private static Result<Space, ValidationError> ValidateSpace(string? raw,
        IReadOnlyDictionary<SpaceId, Space> catalog)
    {
        return SpaceId.Create(raw)
            .MapError(error => (ValidationError)new ValidationError.InvalidSpaceId(error.Raw))
            .Bind(id => catalog.TryGetValue(id, out Space? space)
                ? Result.Ok<Space, ValidationError>(space)
                : Result.Error<Space, ValidationError>(new ValidationError.UnknownSpace(id)));
    }


    private static Result<TimeSlot, ValidationError> ValidateTimeSlot(string? startsAt, string? endsAt,TimeSpan bookingWindow, DateTimeOffset now)
    {
        return TimeSlot.Parse(startsAt, endsAt)
            .MapError(error => (ValidationError)new ValidationError.InvalidTimeSlot(error))
            .Bind(slot => CheckBookingWindow(slot, bookingWindow, now));
    }


    private static Result<TimeSlot, ValidationError> CheckBookingWindow(TimeSlot slot, TimeSpan bookingWindow, DateTimeOffset now)
    {
        if (slot.StartsAt < now)
        {
            return new ValidationError.SlotInPast(slot);
        }

        DateTimeOffset latestStart = now + bookingWindow;
        if (slot.StartsAt > latestStart)
        {
            return new ValidationError.TooFarAhead(slot, latestStart);
        }

        return slot;
    }


    private static Result<Participants, ValidationError> ValidateParticipants(string? raw)
    {
        return Participants.Parse(raw)
            .MapError(error => (ValidationError)new ValidationError.InvalidParticipants(error));
    }


    private static Result<IReadOnlySet<Equipment>, ValidationError> ValidateEquipment(IReadOnlyList<string?> raw)
    {
        List<Result<Equipment, UnknownEquipment>> parsed = [.. raw.Select(EquipmentParser.Parse)];

        List<string?> unknown =
        [
            .. parsed.OfType<Result<Equipment, UnknownEquipment>.Error>().Select(error => error.Value.Raw),
        ];

        if (unknown.Count > 0)
        {
            return Result.Error<IReadOnlySet<Equipment>, ValidationError>(new ValidationError.UnknownEquipment(unknown));
        }

        IReadOnlySet<Equipment> equipment = parsed.OfType<Result<Equipment, UnknownEquipment>.Ok>().Select(ok => ok.Value).ToHashSet();

        return Result.Ok<IReadOnlySet<Equipment>, ValidationError>(equipment);
    }


    private static Result<ReservationRequest.Validated, CreateReservationError> EnsureNotBlocked(
        ReservationRequest.Validated request,
        IReadOnlyDictionary<StudentId, DateTimeOffset> blockedStudents,
        DateTimeOffset now)
    {
        return blockedStudents.TryGetValue(request.StudentId, out DateTimeOffset blockedUntil) && blockedUntil > now
            ? new CreateReservationError.StudentBlocked(request.StudentId, blockedUntil)
            : request;
    }
}
