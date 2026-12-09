using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Approvals.Domain.Errors;

namespace StudySpaces.Approvals.Api.Mapping;


public static class ConfirmReservationErrorMapping
{
    extension(ConfirmReservationError error)
    {
        public Results<Ok<Models.ApprovalResponse>, ValidationProblem, ProblemHttpResult> ToHttpResult() => error switch
        {
            ConfirmReservationError.Validation validation => TypedResults.ValidationProblem(
                validation.Errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(group => group.Key, group => group.Select(e => e.ToMessage()).ToArray()),
                title: "Cererea de aprobare nu este validă."),
            ConfirmReservationError.UnknownLibrarian => TypedResults.Problem(
                title: "Bibliotecarul nu este cunoscut.",
                detail: error.ToString(),
                statusCode: StatusCodes.Status403Forbidden),
            ConfirmReservationError.AlreadyDecided or ConfirmReservationError.NotPending => TypedResults.Problem(
                title: "Rezervarea nu așteaptă o decizie.",
                detail: error.ToString(),
                statusCode: StatusCodes.Status409Conflict),
            _ => throw new UnreachableException(),
        };
    }
}
