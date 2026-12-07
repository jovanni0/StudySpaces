using StudySpaces.Contracts.Events;
using StudySpaces.Usage.Api.Models;
using StudySpaces.Usage.Domain.Commands;
using StudySpaces.Usage.Domain.Events;

namespace StudySpaces.Usage.Api.Mapping;



// Conversii între HTTP, domeniu și evenimente
public static class CheckInMapping
{
    extension(CheckInRequest request)
    {
        public CheckInCommand ToCommand() => new(request.ReservationId, request.StudentId);
    }


    extension(CheckedIn checkedIn)
    {
        public CheckInResponse ToResponse() => new(
            checkedIn.ReservationId.Value,
            checkedIn.StudentId.Value,
            checkedIn.SpaceId.Value,
            checkedIn.CheckedInAt,
            checkedIn.MinutesLate.Value);

        public CheckedInEvent ToIntegrationEvent() => new(
            checkedIn.ReservationId.ToString(),
            checkedIn.StudentId.Value,
            checkedIn.SpaceId.Value,
            checkedIn.CheckedInAt,
            checkedIn.MinutesLate.Value);
    }
}
