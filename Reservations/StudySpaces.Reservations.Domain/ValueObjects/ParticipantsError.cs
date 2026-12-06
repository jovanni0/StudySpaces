namespace StudySpaces.Reservations.Domain.ValueObjects;



public abstract record ParticipantsError
{
    private ParticipantsError()
    { }


    /**
     *  The given number is not an integer.
     */
    public sealed record NotANumber(string? Raw) : ParticipantsError;


    /**
     * The given number is lower then <see cref="Participants.Minimum"/>.
     */
    public sealed record TooFew(int Value) : ParticipantsError;
}
