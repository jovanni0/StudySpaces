using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Usage.Domain.ValueObjects;



// Identificatorul sălii, ex. S-101
public sealed partial record SpaceId
{
    [GeneratedRegex("^S-[0-9]{3}$")]
    private static partial Regex Pattern { get; }

    public string Value { get; }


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



public sealed record InvalidSpaceId(string? Raw);
