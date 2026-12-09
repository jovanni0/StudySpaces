using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public sealed partial record StudentId
{
    [GeneratedRegex("^LM[0-9]{5}$")]
    private static partial Regex Pattern { get; }

    public string Value { get; }


    private StudentId(string value) => Value = value;


    public static Result<StudentId, InvalidStudentId> Create(string? raw) =>
        raw is not null && Pattern.IsMatch(raw)
            ? new StudentId(raw)
            : new InvalidStudentId(raw);


    public override string ToString() => Value;
}
