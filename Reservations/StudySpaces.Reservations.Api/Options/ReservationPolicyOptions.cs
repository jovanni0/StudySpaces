using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudySpaces.Functional;
using StudySpaces.Reservations.Domain.Policies;
using StudySpaces.Reservations.Domain.ValueObjects;

namespace StudySpaces.Reservations.Api.Options;



public sealed class ReservationPolicyOptions
{
    public const string SectionName = "ReservationPolicy";

    [Range(1, 30)]    public int BookingWindowDays { get; set; } = 7;
    [Range(30, 1440)] public int IndividualDailyLimitMinutes { get; set; } = 120;
    [Range(30, 1440)] public int GroupDailyLimitMinutes { get; set; } = 240;
    [Range(1, 100)]   public int MinGroupParticipants { get; set; } = 2;



    public ReservationPolicy ToPolicy()
    {
        return new(
            TimeSpan.FromDays(BookingWindowDays),
            ToDuration(IndividualDailyLimitMinutes, nameof(IndividualDailyLimitMinutes)),
            ToDuration(GroupDailyLimitMinutes, nameof(GroupDailyLimitMinutes)),
            MinGroupParticipants);
    }


    private static Duration ToDuration(int minutes, string setting)
    {
        return Duration.Create(minutes).GetValueOrThrow(_ => new InvalidOperationException(string.Create(
            CultureInfo.InvariantCulture,
            $"{SectionName}:{setting} trebuie să fie multiplu de {Duration.Granularity} minute (este {minutes}).")));
    }
}
