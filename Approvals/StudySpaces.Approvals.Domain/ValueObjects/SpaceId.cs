using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public sealed partial record SpaceId
{
    [GeneratedRegex("^S-[0-9]{3}$")]
    private static partial Regex Pattern { get; }

    public string Value { get; }


    private SpaceId(string value) => Value = value;


    public static Result<SpaceId, InvalidSpaceId> Create(string? raw) =>
        raw is not null && Pattern.IsMatch(raw)
            ? new SpaceId(raw)
            : new InvalidSpaceId(raw);


    public override string ToString() => Value;
}
