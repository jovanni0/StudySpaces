using StudySpaces.Approvals.Domain.Errors;
using StudySpaces.Approvals.Domain.States;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.Operations;


public static class ApprovalValidation
{
    extension(ApprovalRequest.Unvalidated request)
    {
        public Result<ApprovalRequest.Validated, ConfirmReservationError> Validate(
            ApprovalRequest? existing,
            IReadOnlySet<LibrarianId> knownLibrarians)
        {
            if (request.LibrarianId is not null)
            {
                return ValidateManualApproval(request, existing, knownLibrarians);
            }

            Result<ApprovalRequest.Validated, IReadOnlyList<ValidationError>> parsed = Result.Combine(
                ReservationId.Parse(request.ReservationId)
                    .MapError(_ => (ValidationError)new ValidationError.InvalidReservationId(request.ReservationId)),
                StudentId.Create(request.StudentId)
                    .MapError(_ => (ValidationError)new ValidationError.InvalidStudentId(request.StudentId)),
                SpaceId.Create(request.SpaceId)
                    .MapError(_ => (ValidationError)new ValidationError.InvalidSpaceId(request.SpaceId)),
                SpaceTypeParser.Parse(request.SpaceType)
                    .MapError(_ => (ValidationError)new ValidationError.InvalidSpaceType(request.SpaceType)),
                TimeSlot.Parse(request.StartsAt, request.EndsAt)
                    .MapError(error => (ValidationError)new ValidationError.InvalidTimeSlot(error)),
                (reservationId, studentId, spaceId, spaceType, timeSlot) =>
                    new ApprovalRequest.Validated(
                        reservationId, studentId, spaceId, spaceType, timeSlot, Duration.Of(timeSlot), null))
                .MapError(errors => (IReadOnlyList<ValidationError>)errors);

            return parsed
                .MapError(errors => (ConfirmReservationError)new ConfirmReservationError.Validation(errors))
                .Bind(validated => existing is null
                    ? Result.Ok<ApprovalRequest.Validated, ConfirmReservationError>(validated)
                    : Result.Error<ApprovalRequest.Validated, ConfirmReservationError>(
                        new ConfirmReservationError.AlreadyDecided(validated.ReservationId, StatusOf(existing))));
        }
    }


    private static Result<ApprovalRequest.Validated, ConfirmReservationError> ValidateManualApproval(
        ApprovalRequest.Unvalidated request,
        ApprovalRequest? existing,
        IReadOnlySet<LibrarianId> knownLibrarians)
    {
        Result<ReservationId, InvalidReservationId> reservationId = ReservationId.Parse(request.ReservationId);
        if (reservationId is Result<ReservationId, InvalidReservationId>.Error)
        {
            return new ConfirmReservationError.Validation([new ValidationError.InvalidReservationId(request.ReservationId)]);
        }

        ReservationId id = ((Result<ReservationId, InvalidReservationId>.Ok)reservationId).Value;
        if (existing is not ApprovalRequest.Pending pending || pending.ReservationId != id)
        {
            return new ConfirmReservationError.NotPending(id, existing is null ? "NotFound" : StatusOf(existing));
        }

        Result<LibrarianId, InvalidLibrarianId> librarianId = LibrarianId.Create(request.LibrarianId);
        if (librarianId is Result<LibrarianId, InvalidLibrarianId>.Error ||
            !knownLibrarians.Contains(((Result<LibrarianId, InvalidLibrarianId>.Ok)librarianId).Value))
        {
            return new ConfirmReservationError.UnknownLibrarian(request.LibrarianId);
        }

        LibrarianId librarian = ((Result<LibrarianId, InvalidLibrarianId>.Ok)librarianId).Value;
        return new ApprovalRequest.Validated(
            pending.ReservationId,
            pending.StudentId,
            pending.SpaceId,
            pending.SpaceType,
            pending.TimeSlot,
            pending.Duration,
            librarian);
    }


    private static string StatusOf(ApprovalRequest request) => request switch
    {
        ApprovalRequest.Pending => "Pending",
        ApprovalRequest.Approved => "Approved",
        _ => "Decided",
    };
}
