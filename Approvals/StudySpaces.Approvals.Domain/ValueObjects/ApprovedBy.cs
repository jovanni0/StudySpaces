using System.Diagnostics;

namespace StudySpaces.Approvals.Domain.ValueObjects;


public abstract record ApprovedBy
{
    private ApprovedBy()
    { }


    public sealed record Automatic : ApprovedBy;
    public sealed record Librarian(LibrarianId Id) : ApprovedBy;


    public string ToWireValue() => this switch
    {
        Automatic => "Automatic",
        Librarian e => e.Id.Value,
        _ => throw new UnreachableException(),
    };
}
