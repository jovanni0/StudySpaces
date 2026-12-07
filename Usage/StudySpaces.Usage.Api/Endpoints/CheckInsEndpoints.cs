using Microsoft.AspNetCore.Http.HttpResults;
using StudySpaces.Contracts;
using StudySpaces.Events;
using StudySpaces.Functional;
using StudySpaces.Usage.Api.Mapping;
using StudySpaces.Usage.Api.Models;
using StudySpaces.Usage.Data.Queries;
using StudySpaces.Usage.Domain.Errors;
using StudySpaces.Usage.Domain.Events;
using StudySpaces.Usage.Domain.Workflows;

namespace StudySpaces.Usage.Api.Endpoints;



public static class CheckInsEndpoints
{
    public static IEndpointRouteBuilder MapCheckIns(this IEndpointRouteBuilder app)
    {
        app.MapPost("/check-ins", CheckInAsync)
            .WithTags("Check-ins")
            .WithName("CheckIn")
            .WithSummary("Înregistrează prezența (workflow-ul \"Înregistrează prezența\").");

        app.MapGet("/attendances", GetByStudentAsync)
            .WithTags("Check-ins")
            .WithName("GetStudentAttendances")
            .WithSummary("Prezențele așteptate ale unui student și check-in-ul fiecăreia.");

        return app;
    }


    private static async Task<Results<Ok<CheckInResponse>, ValidationProblem, ProblemHttpResult>> CheckInAsync(
        CheckInRequest request,
        CheckInWorkflow workflow,
        IEventSender events,
        CancellationToken cancellationToken)
    {
        Result<CheckedIn, CheckInError> result = await workflow.ExecuteAsync(request.ToCommand(), cancellationToken);

        return await result.Match<Task<Results<Ok<CheckInResponse>, ValidationProblem, ProblemHttpResult>>>(
            async checkedIn =>
            {
                // Publică evenimentul pe topicul usage
                await events.SendAsync(Topics.Usage, checkedIn.ToIntegrationEvent(), cancellationToken);
                return TypedResults.Ok(checkedIn.ToResponse());
            },
            error => Task.FromResult(error.ToHttpResult()));
    }


    private static async Task<Ok<IReadOnlyList<AttendanceRow>>> GetByStudentAsync(
        string studentId, AttendanceQuery query, CancellationToken cancellationToken) =>
        TypedResults.Ok(await query.GetByStudentAsync(studentId, cancellationToken));
}
