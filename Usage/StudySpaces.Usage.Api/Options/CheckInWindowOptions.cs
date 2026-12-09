using System.ComponentModel.DataAnnotations;
using StudySpaces.Usage.Domain.Policies;

namespace StudySpaces.Usage.Api.Options;



// Fereastra de check-in din appsettings.json
public sealed class CheckInWindowOptions
{
    public const string SectionName = "CheckInWindow";

    [Range(0, 120)] public int EarlyMinutes { get; set; } = 10;
    [Range(0, 120)] public int LateMinutes { get; set; } = 15;


    public CheckInWindow ToWindow() => new(TimeSpan.FromMinutes(EarlyMinutes), TimeSpan.FromMinutes(LateMinutes));
}
