using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Usage.Api.Models;
using StudySpaces.Usage.Domain.Errors;

namespace StudySpaces.Usage.Api.Mapping;



// Eroare de domeniu -> cod HTTP
public static class CheckInErrorMapping
{
    extension(CheckInError error)
    {
        public Results<Ok<CheckInResponse>, ValidationProblem, ProblemHttpResult> ToHttpResult() => error switch
        {
            // 400
            CheckInError.Validation validation => TypedResults.ValidationProblem(
                validation.Errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(group => group.Key, group => group.Select(e => e.ToMessage()).ToArray()),
                title: "Cererea de check-in nu este validă."),

            // 404
            CheckInError.UnknownReservation => Problem(error, "Rezervarea nu există sau nu e confirmată.", StatusCodes.Status404NotFound),

            // 403
            CheckInError.NotYourReservation => Problem(error, "Doar titularul rezervării poate face check-in.", StatusCodes.Status403Forbidden),

            // 409
            CheckInError.AlreadyCheckedIn => Problem(error, "Check-in-ul a fost deja înregistrat.", StatusCodes.Status409Conflict),

            // 422
            CheckInError.TooEarly => Problem(error, "E prea devreme pentru check-in.", StatusCodes.Status422UnprocessableEntity),
            CheckInError.TooLate => Problem(error, "Fereastra de check-in s-a închis.", StatusCodes.Status422UnprocessableEntity),

            _ => throw new UnreachableException(),
        };
    }


    private static ProblemHttpResult Problem(CheckInError error, string title, int statusCode) =>
        TypedResults.Problem(title: title, detail: error.ToString(), statusCode: statusCode);
}
