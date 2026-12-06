using System.Diagnostics;
using StudySpaces.Functional;
using StudySpaces.Reservations.Data.Entities;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Data.Mapping;



internal static class EntityMapping
{
    public static Space ToSpace(SpaceEntity entity)
    {
        return Space.Create(
                ToSpaceId(entity.SpaceId),
                ToSpaceType(entity.Type),
                entity.Capacity,
                entity.Equipment.Select(equipment => ToEquipment(equipment.Equipment)))
            .GetValueOrThrow(error => Corrupt("Space", entity.SpaceId, error.ToString()));
    }


    public static SpaceType ToSpaceType(string raw)
    {
        return raw switch
        {
            "Individual" => SpaceType.Individual,
            "Group" => SpaceType.Group,
            _ => throw Corrupt("Space.Type", raw),
        };
    }


    public static string ToColumn(ReservationStatus status) => status switch
    {
        ReservationStatus.Requested => ReservationStatusColumn.Requested,
        ReservationStatus.PendingApproval => ReservationStatusColumn.PendingApproval,
        ReservationStatus.Confirmed => ReservationStatusColumn.Confirmed,
        ReservationStatus.Used => ReservationStatusColumn.Used,
        ReservationStatus.Cancelled => ReservationStatusColumn.Cancelled,
        _ => throw new UnreachableException(),
    };


    public static SpaceId ToSpaceId(string raw) => SpaceId.Create(raw).GetValueOrThrow(_ => Corrupt("SpaceId", raw));
    public static StudentId ToStudentId(string raw) => StudentId.Create(raw).GetValueOrThrow(_ => Corrupt("StudentId", raw));
    public static ReservationId ToReservationId(Guid raw) => ReservationId.Create(raw).GetValueOrThrow(_ => Corrupt("ReservationId", raw.ToString()));
    public static Equipment ToEquipment(string raw) => EquipmentParser.Parse(raw).GetValueOrThrow(_ => Corrupt("Equipment", raw));
    public static TimeSlot ToTimeSlot(DateTimeOffset startsAt, DateTimeOffset endsAt) => TimeSlot.Create(startsAt, endsAt).GetValueOrThrow(error => Corrupt("TimeSlot", error.ToString()));
    private static InvalidDataException Corrupt(string what, string? value, string? detail = null) => new($"Valoare invalidă în baza de date pentru {what}: '{value}'. {detail}");
}
