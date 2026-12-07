namespace StudySpaces.Usage.Data.Queries;



// Un rând din lista prezențelor unui student
public sealed record AttendanceRow(
    Guid ReservationId,
    string StudentId,
    string SpaceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset? CheckedInAt,
    int? MinutesLate
);
