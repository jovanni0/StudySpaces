using StudySpaces.Reservations.Domain.States;
using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.States;



public sealed class ReservationRequestTests
{
    [Theory]
    [MemberData(nameof(AllStates))]
    public void Match_dispatches_to_the_branch_matching_the_actual_state(ReservationRequest request, string expectedBranch)
    {
        string branch = request.Match(
            unvalidated: _ => "unvalidated",
            validated: _ => "validated",
            @checked: _ => "checked",
            created: _ => "created");

        Assert.Equal(expectedBranch, branch);
    }

    public static TheoryData<ReservationRequest, string> AllStates()
    {
        StudentId student = Ok(StudentId.Create("LM12345"));
        Space space = Ok(Space.Create(Ok(SpaceId.Create("S-101")), SpaceType.Group, 4, []));
        TimeSlot slot = Ok(TimeSlot.Parse("2026-12-08T10:00:00+02:00", "2026-12-08T11:00:00+02:00"));
        Participants participants = Ok(Participants.Create(3));
        ReservationId id = Ok(ReservationId.Create(Guid.CreateVersion7()));

        return new()
        {
            { new ReservationRequest.Unvalidated("LM12345", "S-101", null, null, "3", []), "unvalidated" },
            { new ReservationRequest.Validated(student, space, slot, participants, new HashSet<Equipment>()), "validated" },
            { new ReservationRequest.Checked(student, space, slot, participants), "checked" },
            { new ReservationRequest.Created(id, student, space, slot, participants, DateTimeOffset.UnixEpoch), "created" },
        };
    }
}
