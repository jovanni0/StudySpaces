using StudySpaces.Usage.Domain.Policies;
using StudySpaces.Usage.Domain.ReadModels;
using StudySpaces.Usage.Domain.ValueObjects;
using static StudySpaces.Usage.Domain.Tests.ResultAssert;

namespace StudySpaces.Usage.Domain.Tests;



// Date de test comune
internal static class TestData
{
    public const string ReservationIdText = "01a24c97-439c-7dbd-bb83-f0937b3b836f";
    public const string Owner = "LM12345";

    public static readonly DateTimeOffset StartsAt = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    public static readonly CheckInWindow Window = new(TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(15));

    public static ExpectedAttendance Attendance() => new(
        Ok(ReservationId.Parse(ReservationIdText)),
        Ok(StudentId.Create(Owner)),
        Ok(SpaceId.Create("S-101")),
        Ok(TimeSlot.Create(StartsAt, StartsAt.AddHours(2))));
}
