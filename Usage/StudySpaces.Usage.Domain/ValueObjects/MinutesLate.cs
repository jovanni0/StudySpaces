using System.Globalization;

namespace StudySpaces.Usage.Domain.ValueObjects;



// Minutele de întârziere, minim 0
public sealed record MinutesLate
{
    public int Value { get; }


    private MinutesLate(int value)
    {
        Value = value;
    }


    public static MinutesLate Between(DateTimeOffset startsAt, DateTimeOffset checkedInAt) =>
        new(Math.Max(0, (int)(checkedInAt - startsAt).TotalMinutes));


    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
