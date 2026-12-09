using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Options;
using StudySpaces.Approvals.Api.Endpoints;
using StudySpaces.Approvals.Api.Messaging;
using StudySpaces.Approvals.Api.Options;
using StudySpaces.Approvals.Data;
using StudySpaces.Approvals.Domain.ValueObjects;
using StudySpaces.Approvals.Domain.Workflows;
using StudySpaces.Contracts.Events;
using StudySpaces.Events.ServiceBus;
using StudySpaces.Hosting;


WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddApprovalsData(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Lipsește ConnectionStrings:DefaultConnection. Setați-l cu dotnet user-secrets (vezi README)."));

builder.Services
    .AddOptions<ApprovalPolicyOptions>()
    .Bind(builder.Configuration.GetSection(ApprovalPolicyOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(services =>
    services.GetRequiredService<IOptions<ApprovalPolicyOptions>>().Value.ToPolicy());
builder.Services.AddSingleton<IReadOnlySet<LibrarianId>>(services =>
    services.GetRequiredService<IOptions<ApprovalPolicyOptions>>().Value.ToLibrarians());

builder.Services.AddClock(builder.Environment);
builder.Services.AddUiCors(builder.Configuration);
builder.Services.AddScoped<ConfirmReservationWorkflow>();

builder.Services.AddAzureClients(azure => azure.AddServiceBusClient(
    builder.Configuration.GetConnectionString("ServiceBus")
    ?? throw new InvalidOperationException(
        "Lipsește ConnectionStrings:ServiceBus. Porniți emulatorul (docker compose up) sau setați-l în configurație.")));
builder.Services.AddServiceBusEventSender(builder.Configuration);

builder.Services.AddServiceBusEventListener()
    .AddHandler<ReservationCreatedEvent, ReservationCreatedHandler>();

builder.Services.AddHostedService<ApprovalsEventsWorker>();

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.RespectNullableAnnotations = true);
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "StudySpaces.Approvals.Api v1"));
    app.MapDevClock();
}
else
{
    app.UseHttpsRedirection();
}

app.MapApprovals();
app.Run();
