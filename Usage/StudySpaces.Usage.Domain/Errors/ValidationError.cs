using System.Diagnostics;

namespace StudySpaces.Usage.Domain.Errors;



public abstract record ValidationError
{
    private ValidationError()
    { }


    public sealed record InvalidReservationId(string? Raw) : ValidationError;
    public sealed record InvalidStudentId(string? Raw) : ValidationError;


    public string Code => GetType().Name;


    public string ToMessage() => this switch
    {
        InvalidReservationId e => $"Invalid reservation id ({e.Raw ?? "<missing>"})",
        InvalidStudentId e => $"Invalid student id ({e.Raw ?? "<missing>"})",
        _ => throw new UnreachableException(),
    };
}
