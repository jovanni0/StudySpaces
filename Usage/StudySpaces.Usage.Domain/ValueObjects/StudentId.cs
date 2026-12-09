using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Usage.Domain.ValueObjects;



// Numărul matricol, ex. LM12345
public sealed partial record StudentId
{
    [GeneratedRegex("^LM[0-9]{5}$")]
    private static partial Regex Pattern { get; }

    public string Value { get; }


    private StudentId(string value)
    {
        Value = value;
    }


    public static Result<StudentId, InvalidStudentId> Create(string? raw)
    {
        return raw is not null && Pattern.IsMatch(raw)
            ? new StudentId(raw)
            : new InvalidStudentId(raw);
    }


    public override string ToString() => Value;
}



public sealed record InvalidStudentId(string? Raw);
