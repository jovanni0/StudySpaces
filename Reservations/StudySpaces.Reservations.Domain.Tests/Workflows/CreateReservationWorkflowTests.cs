using StudySpaces.Reservations.Domain.Commands;
using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.Events;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;
using StudySpaces.Reservations.Domain.Workflows;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.Workflows;



public sealed class CreateReservationWorkflowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    private static readonly ReservationPolicy Policy = new(
        BookingWindow: TimeSpan.FromDays(7),
        IndividualDailyLimit: Ok(Duration.Create(120)),
        GroupDailyLimit: Ok(Duration.Create(240)),
        MinGroupParticipants: 2);

    private static readonly Space GroupRoom =
        Ok(Space.Create(Ok(SpaceId.Create("S-101")), SpaceType.Group, 4, [Equipment.Whiteboard]));

    [Fact]
    public async Task ExecuteAsync_on_the_happy_path_saves_once_and_returns_the_event()
    {
        RecordingReservationsRepository reservations = new();
        CreateReservationWorkflow workflow = Workflow(reservations);

        ReservationCreated created = Ok(await workflow.ExecuteAsync(Command(), CancellationToken.None));

        ReservationRequest.Created saved = Assert.Single(reservations.Saved);
        Assert.Equal(saved.Id, created.Id);
        Assert.Equal(Now, created.CreatedAt);
        Assert.Equal(SpaceType.Group, created.SpaceType);
    }

    [Fact]
    public async Task ExecuteAsync_on_a_validation_failure_saves_nothing()
    {
        RecordingReservationsRepository reservations = new();

        CreateReservationError error = Error(await Workflow(reservations)
            .ExecuteAsync(Command(studentId: "x"), CancellationToken.None));

        Assert.IsType<CreateReservationError.Validation>(error);
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task ExecuteAsync_on_a_rule_violation_saves_nothing()
    {
        RecordingReservationsRepository reservations = new();

        CreateReservationError error = Error(await Workflow(reservations)
            .ExecuteAsync(Command(participants: "1"), CancellationToken.None));

        CreateReservationError.RulesViolated violated = Assert.IsType<CreateReservationError.RulesViolated>(error);
        Assert.IsType<RuleViolation.TooFewParticipants>(Assert.Single(violated.Violations));
        Assert.Empty(reservations.Saved);
    }

    [Fact]
    public async Task ExecuteAsync_reports_a_slot_taken_between_reading_and_saving()
    {
        RecordingReservationsRepository reservations = new([], loseTheRaceOnSave: true);

        CreateReservationError error = Error(await Workflow(reservations).ExecuteAsync(Command(), CancellationToken.None));

        Assert.IsType<CreateReservationError.SlotUnavailable>(error);
    }

    [Fact]
    public void Create_is_pure_and_stamps_the_supplied_id_and_time()
    {
        ReservationId id = ReservationId.New();

        ReservationRequest.Created created = Ok(CreateReservationWorkflow.Create(
            Command(),
            new Dictionary<SpaceId, Space> { [GroupRoom.Id] = GroupRoom },
            new Dictionary<StudentId, DateTimeOffset>(),
            [],
            Policy,
            id,
            Now));

        Assert.Equal(id, created.Id);
        Assert.Equal(Now, created.CreatedAt);
    }

    private static CreateReservationWorkflow Workflow(RecordingReservationsRepository reservations) =>
        new(new InMemorySpacesRepository(GroupRoom), new InMemoryBlockedStudentsRepository(), reservations,
            Policy, new FixedTimeProvider(Now));

    private static CreateReservationCommand Command(string studentId = "LM12345", string participants = "3") =>
        new(studentId, "S-101", "2026-12-08T10:00:00+02:00", "2026-12-08T12:00:00+02:00", participants, ["Whiteboard"]);
}
