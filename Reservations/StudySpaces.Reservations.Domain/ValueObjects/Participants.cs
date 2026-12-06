using System.Globalization;
using StudySpaces.Functional;

namespace StudySpaces.Reservations.Domain.ValueObjects;



public sealed record Participants
{
    public const int Minimum = 1;

    public int Value { get; }



    /**
     *  Participants
     */
    private Participants(int value)
    {
        Value = value;
    }


    public static Result<Participants, ParticipantsError> Create(int value)
    {
        return value >= Minimum
            ? new Participants(value)
            : new ParticipantsError.TooFew(value);
    }


    public static Result<Participants, ParticipantsError> Parse(string? raw)
    {
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? Create(value)
            : new ParticipantsError.NotANumber(raw);
    }


    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
