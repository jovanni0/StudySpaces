using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudySpaces.Approvals.Domain.Policies;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Api.Options;


public sealed class ApprovalPolicyOptions
{
    public const string SectionName = "ApprovalPolicy";

    [Range(30, 1440)]
    public int ApprovalThresholdMinutes { get; set; } = 120;

    [Range(0, 1440)]
    public int ReminderLeadMinutes { get; set; } = 30;

    [MinLength(1)]
    public string[] LibrarianIds { get; set; } = ["B-01", "B-02", "B-03"];


    public ApprovalPolicy ToPolicy() => new(
        ToDuration(ApprovalThresholdMinutes, nameof(ApprovalThresholdMinutes)),
        TimeSpan.FromMinutes(ReminderLeadMinutes));


    public IReadOnlySet<LibrarianId> ToLibrarians() =>
        LibrarianIds.Select(raw => LibrarianId.Create(raw)
                .GetValueOrThrow(_ => new InvalidOperationException(
                    $"{SectionName}:LibrarianIds conține un ID invalid: '{raw}'.")))
            .ToHashSet();


    private static Duration ToDuration(int minutes, string setting) =>
        Duration.Create(minutes).GetValueOrThrow(_ => new InvalidOperationException(string.Create(
            CultureInfo.InvariantCulture,
            $"{SectionName}:{setting} trebuie să fie multiplu de {Duration.Granularity} minute (este {minutes}).")));
}
