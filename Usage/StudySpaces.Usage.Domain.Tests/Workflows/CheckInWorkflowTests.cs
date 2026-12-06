using StudySpaces.Usage.Domain.Commands;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.Events;
using StudySpaces.Usage.Domain.Workflows;
using Xunit;
using static StudySpaces.Usage.Domain.Tests.ResultAssert;
using static StudySpaces.Usage.Domain.Tests.TestData;

namespace StudySpaces.Usage.Domain.Tests.Workflows;



public sealed class CheckInWorkflowTests
{
    private static readonly DateTimeOffset FiveMinutesLate = StartsAt.AddMinutes(5);

    [Fact]
    public async Task Happy_path_saves_once_and_returns_the_event()
    {
        InMemoryAttendanceRepository repository = await WithExpectedAttendance();

        CheckedIn checkedIn = Ok(await Workflow(repository).ExecuteAsync(Command(), CancellationToken.None));

        Assert.Single(repository.CheckIns);
        Assert.Equal(FiveMinutesLate, checkedIn.CheckedInAt);
        Assert.Equal(5, checkedIn.MinutesLate.Value);
    }

    [Fact]
    public async Task Second_check_in_is_rejected_and_nothing_new_is_saved()
    {
        InMemoryAttendanceRepository repository = await WithExpectedAttendance();
        CheckInWorkflow workflow = Workflow(repository);
        await workflow.ExecuteAsync(Command(), CancellationToken.None);

        CheckInError error = Error(await workflow.ExecuteAsync(Command(), CancellationToken.None));

        Assert.IsType<CheckInError.AlreadyCheckedIn>(error);
        Assert.Single(repository.CheckIns);
    }

    [Fact]
    public async Task Invalid_command_saves_nothing()
    {
        InMemoryAttendanceRepository repository = await WithExpectedAttendance();

        Assert.IsType<CheckInError.Validation>(
            Error(await Workflow(repository).ExecuteAsync(new CheckInCommand("abc", Owner), CancellationToken.None)));
        Assert.Empty(repository.CheckIns);
    }

    [Fact]
    public async Task Check_in_saved_concurrently_by_someone_else_is_reported()
    {
        InMemoryAttendanceRepository repository = await WithExpectedAttendance(loseTheRaceOnSave: true);

        Assert.IsType<CheckInError.AlreadyCheckedIn>(
            Error(await Workflow(repository).ExecuteAsync(Command(), CancellationToken.None)));
    }

    [Fact]
    public void Run_is_pure_and_stamps_the_supplied_time()
    {
        Domain.States.CheckIn.Recorded recorded = Ok(CheckInWorkflow.Run(Command(), Attendance(), null, Window, FiveMinutesLate));

        Assert.Equal(FiveMinutesLate, recorded.CheckedInAt);
    }


    private static async Task<InMemoryAttendanceRepository> WithExpectedAttendance(bool loseTheRaceOnSave = false)
    {
        InMemoryAttendanceRepository repository = new(loseTheRaceOnSave);
        await repository.AddExpectedAsync(Attendance(), CancellationToken.None);
        return repository;
    }

    private static CheckInWorkflow Workflow(InMemoryAttendanceRepository repository) =>
        new(repository, Window, new FixedTimeProvider(FiveMinutesLate));

    private static CheckInCommand Command() => new(ReservationIdText, Owner);
}
