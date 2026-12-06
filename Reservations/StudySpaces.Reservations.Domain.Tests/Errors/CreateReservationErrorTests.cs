using StudySpaces.Reservations.Domain.Errors;
using StudySpaces.Reservations.Domain.ValueObjects;
using Xunit;
using static StudySpaces.Reservations.Domain.Tests.ResultAssert;

namespace StudySpaces.Reservations.Domain.Tests.Errors;



public sealed class CreateReservationErrorTests
{
    private static readonly TimeSlot Slot = Ok(TimeSlot.Parse("2026-12-08T10:00:00+02:00", "2026-12-08T11:00:00+02:00"));
    private static readonly Participants Three = Ok(Participants.Create(3));

    [Fact]
    public void Validation_produces_one_message_per_error()
    {
        CreateReservationError error = new CreateReservationError.Validation(
        [
            new ValidationError.InvalidStudentId("x"),
            new ValidationError.InvalidSpaceId(null),
            new ValidationError.UnknownSpace(Ok(SpaceId.Create("S-999"))),
            new ValidationError.InvalidTimeSlot(new TimeSlotError.NotAligned(Slot.StartsAt, Slot.EndsAt)),
            new ValidationError.SlotInPast(Slot),
            new ValidationError.TooFarAhead(Slot, Slot.StartsAt),
            new ValidationError.InvalidParticipants(new ParticipantsError.TooFew(0)),
            new ValidationError.UnknownEquipment(["Printer"]),
        ]);

        Assert.Equal(8, error.ToMessages().Count);
    }

    [Fact]
    public void RulesViolated_produces_one_message_per_violation()
    {
        Duration oneHour = Ok(Duration.Create(60));
        CreateReservationError error = new CreateReservationError.RulesViolated(
        [
            new RuleViolation.DailyLimitExceeded(SpaceType.Individual, oneHour, oneHour, oneHour),
            new RuleViolation.CapacityExceeded(Three, 1),
            new RuleViolation.TooFewParticipants(Three, 4),
            new RuleViolation.MissingEquipment([Equipment.Projector]),
        ]);

        Assert.Equal(4, error.ToMessages().Count);
    }

    [Fact]
    public void Single_errors_produce_a_single_message_and_ToString_joins_them()
    {
        CreateReservationError blocked = new CreateReservationError.StudentBlocked(
            Ok(StudentId.Create("LM99999")), DateTimeOffset.UnixEpoch);
        CreateReservationError unavailable = new CreateReservationError.SlotUnavailable(
            Ok(SpaceId.Create("S-101")), Slot, [ReservationId.New()]);

        Assert.Single(blocked.ToMessages());
        Assert.Single(unavailable.ToMessages());
        Assert.Contains("LM99999", blocked.ToString(), StringComparison.Ordinal);
    }
}
