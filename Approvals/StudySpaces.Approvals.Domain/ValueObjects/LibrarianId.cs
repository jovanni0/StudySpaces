using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public sealed partial record LibrarianId
{
    [GeneratedRegex("^B-[0-9]{2}$")]
    private static partial Regex Pattern { get; }

    public string Value { get; }


    private LibrarianId(string value) => Value = value;


    public static Result<LibrarianId, InvalidLibrarianId> Create(string? raw) =>
        raw is not null && Pattern.IsMatch(raw)
            ? new LibrarianId(raw)
            : new InvalidLibrarianId(raw);


    public override string ToString() => Value;
}
