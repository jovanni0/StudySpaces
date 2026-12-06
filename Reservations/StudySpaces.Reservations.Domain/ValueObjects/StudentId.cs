using System.Text.RegularExpressions;
using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public sealed partial record StudentId
{
    [GeneratedRegex(PatternText)]
    private static partial Regex Pattern { get; }

    public const string PatternText = "^LM[0-9]{5}$";

    public string Value { get; }



    /**
     *  StudentId
     */
    private StudentId(string value)
    {
        this.Value = value;
    }


    public static Result<StudentId, InvalidStudentId> Create(string? raw)
    {
        return raw is not null && Pattern.IsMatch(raw)
            ? new StudentId(raw)
            : new InvalidStudentId(raw);
    }


    public override string ToString() => Value;
}
