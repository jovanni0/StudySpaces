using System.Globalization;
using StudySpaces.Functional;

namespace StudySpaces.Usage.Domain.ValueObjects;



// Identificatorul rezervării
public sealed record ReservationId
{
    public Guid Value { get; }


    private ReservationId(Guid value)
    {
        Value = value;
    }


    public static Result<ReservationId, InvalidReservationId> Create(Guid value)
    {
        return value != Guid.Empty
            ? new ReservationId(value)
            : new InvalidReservationId(value.ToString());
    }


    public static Result<ReservationId, InvalidReservationId> Parse(string? raw)
    {
        return Guid.TryParse(raw, CultureInfo.InvariantCulture, out Guid value)
            ? Create(value)
            : new InvalidReservationId(raw);
    }


    public override string ToString() => Value.ToString();
}



public sealed record InvalidReservationId(string? Raw);
