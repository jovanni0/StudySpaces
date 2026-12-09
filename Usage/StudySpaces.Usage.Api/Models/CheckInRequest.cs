namespace StudySpaces.Usage.Api.Models;



// Cererea HTTP de check-in
public sealed record CheckInRequest(string? ReservationId, string? StudentId);
