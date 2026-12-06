using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Reservations.Api.Models;
using StudySpaces.Reservations.Domain.Errors;

namespace StudySpaces.Reservations.Api.Mapping;



public static class CreateReservationErrorMapping
{
    extension(CreateReservationError error)
    {
        public Results<Created<ReservationResponse>, ValidationProblem, ProblemHttpResult> ToHttpResult() => error switch
        {
            // 400: datele cererii sunt greșite.
            CreateReservationError.Validation validation => TypedResults.ValidationProblem(
                validation.Errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(group => group.Key, group => group.Select(e => e.ToMessage()).ToArray()),
                title: "Cererea de rezervare nu este validă."),

            // 403: cererea e corectă, dar studentul nu are voie să rezerve acum.
            CreateReservationError.StudentBlocked => TypedResults.Problem(
                title: "Studentul nu poate face rezervări.",
                detail: error.ToString(),
                statusCode: StatusCodes.Status403Forbidden),

            // 422: cererea e corectă, dar încalcă regulile de business.
            CreateReservationError.RulesViolated violated => TypedResults.Problem(
                title: "Rezervarea încalcă regulile.",
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?>
                {
                    ["errors"] = violated.Violations
                        .GroupBy(v => v.Code)
                        .ToDictionary(group => group.Key, group => group.Select(v => v.ToMessage()).ToArray()),
                }),

            // 409: totul e corect, dar intervalul e deja ocupat.
            CreateReservationError.SlotUnavailable unavailable => TypedResults.Problem(
                title: "Intervalul este deja rezervat.",
                detail: error.ToString(),
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?>
                {
                    ["conflicts"] = unavailable.Conflicts.Select(id => id.Value).ToArray(),
                }),

            _ => throw new UnreachableException(),
        };
    }
}
