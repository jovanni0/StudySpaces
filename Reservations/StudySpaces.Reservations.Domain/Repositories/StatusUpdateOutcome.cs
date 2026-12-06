namespace StudySpaces.Reservations.Domain.Repositories;


public enum StatusUpdateOutcome
{
    /// <summary>Statusul a fost schimbat.</summary>
    Advanced,

    /// <summary>Rezervarea era deja în acel status sau mai departe; nimic de făcut (duplicat sau mesaj întârziat).</summary>
    Ignored,

    /// <summary>Rezervarea nu există.</summary>
    NotFound,
}
