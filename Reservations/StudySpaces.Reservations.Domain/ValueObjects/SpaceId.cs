using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public sealed partial record SpaceId
{
    [GeneratedRegex(PatternText)]
    private static partial Regex Pattern { get; }

    public const string PatternText = "^S-[0-9]{3}$";

    public string Value { get; }


    /**
     *  SpaceId
     */
    private SpaceId(string value)
    {
        Value = value;
    }


    public static Result<SpaceId, InvalidSpaceId> Create(string? raw)
    {
        return raw is not null && Pattern.IsMatch(raw)
            ? new SpaceId(raw)
            : new InvalidSpaceId(raw);
    }


    public override string ToString() => Value;
}
