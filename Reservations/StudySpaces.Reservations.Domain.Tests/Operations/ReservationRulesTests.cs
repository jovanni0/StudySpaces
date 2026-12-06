using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Operations;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.ReadModels;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.Operations;



public sealed class ReservationRulesTests
{
    private static readonly ReservationPolicy Policy = new(
        BookingWindow: TimeSpan.FromDays(7),
        IndividualDailyLimit: Ok(Duration.Create(120)),
        GroupDailyLimit: Ok(Duration.Create(240)),
        MinGroupParticipants: 2);

    private static readonly StudentId Student = Ok(StudentId.Create("LM12345"));
    private static readonly StudentId OtherStudent = Ok(StudentId.Create("LM54321"));

    private static readonly Space GroupRoom =
        Ok(Space.Create(Ok(SpaceId.Create("S-101")), SpaceType.Group, 4, [Equipment.Whiteboard]));

    private static readonly Space SingleRoom =
        Ok(Space.Create(Ok(SpaceId.Create("S-001")), SpaceType.Individual, 1, []));

    [Fact]
    public void CheckRules_accepts_a_request_that_respects_every_rule()
    {
        ReservationRequest.Checked @checked = Ok(Request().CheckRules([], Policy));

        Assert.Equal(Student, @checked.StudentId);
        Assert.Equal(GroupRoom, @checked.Space);
    }

    [Fact]
    public void CheckRules_rejects_a_request_that_exceeds_the_daily_limit()
    {
        ActiveReservation earlier = Existing(Student, SpaceType.Group, "08:00", "11:00"); // 3h deja rezervate

        RuleViolation.DailyLimitExceeded violation = Assert.IsType<RuleViolation.DailyLimitExceeded>(
            Assert.Single(Error(Request().CheckRules([earlier], Policy)))); // + 2h cerute > 4h

        Assert.Equal(180, violation.AlreadyReserved.Minutes);
        Assert.Equal(120, violation.Requested.Minutes);
        Assert.Equal(240, violation.Limit.Minutes);
    }

    [Fact]
    public void CheckRules_accepts_a_request_that_reaches_the_daily_limit_exactly()
    {
        ActiveReservation earlier = Existing(Student, SpaceType.Group, "08:00", "10:00"); // 2h + 2h = 4h

        Ok(Request().CheckRules([earlier], Policy));
    }

    [Fact]
    public void CheckRules_counts_only_the_same_student_day_and_space_type()
    {
        ActiveReservation[] unrelated =
        [
            Existing(OtherStudent, SpaceType.Group, "08:00", "12:00"),
            Existing(Student, SpaceType.Individual, "08:00", "10:00"),
            Existing(Student, SpaceType.Group, "08:00", "12:00", day: "2026-12-09"),
        ];

        Ok(Request().CheckRules(unrelated, Policy));
    }

    [Fact]
    public void CheckRules_rejects_more_participants_than_the_room_holds()
    {
        Assert.IsType<RuleViolation.CapacityExceeded>(
            Assert.Single(Error(Request(participants: 5).CheckRules([], Policy))));
    }

    [Fact]
    public void CheckRules_rejects_a_group_room_for_a_single_person()
    {
        Assert.IsType<RuleViolation.TooFewParticipants>(
            Assert.Single(Error(Request(participants: 1).CheckRules([], Policy))));
    }

    [Fact]
    public void CheckRules_allows_a_single_person_in_an_individual_room()
    {
        Ok(Request(space: SingleRoom, participants: 1, equipment: []).CheckRules([], Policy));
    }

    [Fact]
    public void CheckRules_rejects_equipment_the_room_does_not_have()
    {
        RuleViolation.MissingEquipment violation = Assert.IsType<RuleViolation.MissingEquipment>(
            Assert.Single(Error(Request(equipment: [Equipment.Whiteboard, Equipment.Projector]).CheckRules([], Policy))));

        Assert.Equal([Equipment.Projector], violation.Missing);
    }

    [Fact]
    public void CheckRules_reports_every_violated_rule_at_once()
    {
        IReadOnlyList<RuleViolation> violations =
            Error(Request(participants: 5, equipment: [Equipment.Projector]).CheckRules([], Policy));

        Assert.Collection(violations,
            violation => Assert.IsType<RuleViolation.CapacityExceeded>(violation),
            violation => Assert.IsType<RuleViolation.MissingEquipment>(violation));
    }

    private static ReservationRequest.Validated Request(
        Space? space = null,
        int participants = 3,
        IReadOnlyList<Equipment>? equipment = null) =>
        new(
            Student,
            space ?? GroupRoom,
            Slot("10:00", "12:00"),
            Ok(Participants.Create(participants)),
            (equipment ?? [Equipment.Whiteboard]).ToHashSet());

    private static ActiveReservation Existing(
        StudentId student, SpaceType type, string start, string end, string day = "2026-12-08") =>
        new(ReservationId.New(), student, Ok(SpaceId.Create("S-102")), type, Slot(start, end, day));

    private static TimeSlot Slot(string start, string end, string day = "2026-12-08") =>
        Ok(TimeSlot.Parse($"{day}T{start}:00+02:00", $"{day}T{end}:00+02:00"));
}
