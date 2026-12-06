using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Operations;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.Operations;



public sealed class ReservationValidationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.FromHours(2));

    private static readonly ReservationPolicy Policy = new(
        BookingWindow: TimeSpan.FromDays(7),
        IndividualDailyLimit: Ok(Duration.Create(120)),
        GroupDailyLimit: Ok(Duration.Create(240)),
        MinGroupParticipants: 2);

    private static readonly Space GroupRoom =
        Ok(Space.Create(Ok(SpaceId.Create("S-101")), SpaceType.Group, 4, [Equipment.Whiteboard]));

    private static readonly IReadOnlyDictionary<SpaceId, Space> Catalog =
        new Dictionary<SpaceId, Space> { [GroupRoom.Id] = GroupRoom };

    private static readonly IReadOnlyDictionary<StudentId, DateTimeOffset> NoBlocks =
        new Dictionary<StudentId, DateTimeOffset>();

    [Fact]
    public void Validate_turns_a_correct_request_into_value_objects()
    {
        ReservationRequest.Validated validated = Ok(Request().Validate(Catalog, NoBlocks, Policy, Now));

        Assert.Equal("LM12345", validated.StudentId.Value);
        Assert.Equal(GroupRoom, validated.Space);
        Assert.Equal(120, validated.TimeSlot.Duration.Minutes);
        Assert.Equal(3, validated.Participants.Value);
        Assert.Equal([Equipment.Whiteboard], validated.RequiredEquipment);
    }

    [Fact]
    public void Validate_reports_every_invalid_field_at_once()
    {
        ReservationRequest.Unvalidated request = Request(
            studentId: "x",
            spaceId: "room",
            startsAt: "2026-12-08T10:15:00+02:00",
            participants: "zero",
            equipment: ["Printer", "Laser"]);

        CreateReservationError.Validation validation =
            Assert.IsType<CreateReservationError.Validation>(Error(request.Validate(Catalog, NoBlocks, Policy, Now)));

        Assert.Collection(validation.Errors,
            error => Assert.IsType<ValidationError.InvalidStudentId>(error),
            error => Assert.IsType<ValidationError.InvalidSpaceId>(error),
            error => Assert.IsType<ValidationError.InvalidTimeSlot>(error),
            error => Assert.IsType<ValidationError.InvalidParticipants>(error),
            error => Assert.Equal(["Printer", "Laser"], Assert.IsType<ValidationError.UnknownEquipment>(error).Unknown));
    }

    [Fact]
    public void Validate_rejects_a_space_that_is_not_in_the_catalog()
    {
        CreateReservationError.Validation validation = Assert.IsType<CreateReservationError.Validation>(
            Error(Request(spaceId: "S-999").Validate(Catalog, NoBlocks, Policy, Now)));

        Assert.IsType<ValidationError.UnknownSpace>(Assert.Single(validation.Errors));
    }

    [Fact]
    public void Validate_rejects_a_slot_in_the_past()
    {
        CreateReservationError.Validation validation = Assert.IsType<CreateReservationError.Validation>(
            Error(Request(startsAt: "2026-12-07T10:00:00+02:00", endsAt: "2026-12-07T11:00:00+02:00")
                .Validate(Catalog, NoBlocks, Policy, Now)));

        Assert.IsType<ValidationError.SlotInPast>(Assert.Single(validation.Errors));
    }

    [Fact]
    public void Validate_rejects_a_slot_beyond_the_booking_window()
    {
        CreateReservationError.Validation validation = Assert.IsType<CreateReservationError.Validation>(
            Error(Request(startsAt: "2026-12-15T10:00:00+02:00", endsAt: "2026-12-15T11:00:00+02:00")
                .Validate(Catalog, NoBlocks, Policy, Now)));

        Assert.IsType<ValidationError.TooFarAhead>(Assert.Single(validation.Errors));
    }

    [Fact]
    public void Validate_accepts_a_slot_starting_exactly_at_the_end_of_the_booking_window()
    {
        Ok(Request(startsAt: "2026-12-14T12:00:00+02:00", endsAt: "2026-12-14T13:00:00+02:00")
            .Validate(Catalog, NoBlocks, Policy, Now));
    }

    [Fact]
    public void Validate_rejects_a_student_with_an_active_block()
    {
        StudentId student = Ok(StudentId.Create("LM12345"));
        Dictionary<StudentId, DateTimeOffset> blocks = new() { [student] = Now.AddDays(3) };

        CreateReservationError.StudentBlocked blocked = Assert.IsType<CreateReservationError.StudentBlocked>(
            Error(Request().Validate(Catalog, blocks, Policy, Now)));

        Assert.Equal(Now.AddDays(3), blocked.BlockedUntil);
    }

    [Fact]
    public void Validate_ignores_a_block_that_has_already_expired()
    {
        StudentId student = Ok(StudentId.Create("LM12345"));
        Dictionary<StudentId, DateTimeOffset> blocks = new() { [student] = Now.AddDays(-1) };

        Ok(Request().Validate(Catalog, blocks, Policy, Now));
    }

    private static ReservationRequest.Unvalidated Request(
        string? studentId = "LM12345",
        string? spaceId = "S-101",
        string? startsAt = "2026-12-08T10:00:00+02:00",
        string? endsAt = "2026-12-08T12:00:00+02:00",
        string? participants = "3",
        IReadOnlyList<string?>? equipment = null) =>
        new(studentId, spaceId, startsAt, endsAt, participants, equipment ?? ["Whiteboard"]);
}
