using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Operations;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.Operations;



public sealed class ReservationBookingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.FromHours(2));

    private static readonly Space GroupRoom =
        Ok(Space.Create(Ok(SpaceId.Create("S-101")), SpaceType.Group, 4, []));

    private static readonly SpaceId OtherRoom = Ok(SpaceId.Create("S-102"));

    [Fact]
    public void Reserve_creates_the_reservation_when_the_slot_is_free()
    {
        ReservationId id = ReservationId.New();

        ReservationRequest.Created created = Ok(Request().Reserve([], id, Now));

        Assert.Equal(id, created.Id);
        Assert.Equal(Now, created.CreatedAt);
        Assert.Equal(GroupRoom, created.Space);
    }

    [Fact]
    public void Reserve_rejects_a_slot_that_overlaps_existing_reservations_and_lists_them()
    {
        ActiveReservation first = Existing(GroupRoom.Id, "09:00", "11:00");
        ActiveReservation second = Existing(GroupRoom.Id, "11:30", "13:00");

        CreateReservationError.SlotUnavailable error = Error(Request().Reserve([first, second], ReservationId.New(), Now));

        Assert.Equal(GroupRoom.Id, error.SpaceId);
        Assert.Equal([first.Id, second.Id], error.Conflicts);
    }

    [Fact]
    public void Reserve_accepts_a_slot_that_only_touches_another_reservation()
    {
        ActiveReservation before = Existing(GroupRoom.Id, "08:00", "10:00"); // se termină exact când începe cererea
        ActiveReservation after = Existing(GroupRoom.Id, "12:00", "14:00");  // începe exact când se termină cererea

        Ok(Request().Reserve([before, after], ReservationId.New(), Now));
    }

    [Fact]
    public void Reserve_ignores_reservations_of_other_spaces()
    {
        ActiveReservation sameTimeElsewhere = Existing(OtherRoom, "10:00", "12:00");

        Ok(Request().Reserve([sameTimeElsewhere], ReservationId.New(), Now));
    }

    private static ReservationRequest.Checked Request() =>
        new(Ok(StudentId.Create("LM12345")), GroupRoom, Slot("10:00", "12:00"), Ok(Participants.Create(3)));

    private static ActiveReservation Existing(SpaceId space, string start, string end) =>
        new(ReservationId.New(), Ok(StudentId.Create("LM54321")), space, SpaceType.Group, Slot(start, end));

    private static TimeSlot Slot(string start, string end) =>
        Ok(TimeSlot.Parse($"2026-12-08T{start}:00+02:00", $"2026-12-08T{end}:00+02:00"));
}
