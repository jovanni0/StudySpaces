using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Options;
using StudySpaces.Contracts.Events;
using StudySpaces.Events.ServiceBus;
using StudySpaces.Hosting;
using StudySpaces.Usage.Api.Endpoints;
using StudySpaces.Usage.Api.Messaging;
using StudySpaces.Usage.Api.Options;
using StudySpaces.Usage.Data;
using StudySpaces.Usage.Domain.Workflows;



WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddUsageData(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Lipsește ConnectionStrings:DefaultConnection. Setați-l cu dotnet user-secrets (vezi README)."));

builder.Services
    .AddOptions<CheckInWindowOptions>()
    .Bind(builder.Configuration.GetSection(CheckInWindowOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(services =>
    services.GetRequiredService<IOptions<CheckInWindowOptions>>().Value.ToWindow());

builder.Services.AddClock(builder.Environment);
builder.Services.AddUiCors(builder.Configuration);
builder.Services.AddScoped<CheckInWorkflow>();

builder.Services.AddAzureClients(azure => azure.AddServiceBusClient(
    builder.Configuration.GetConnectionString("ServiceBus")
    ?? throw new InvalidOperationException(
        "Lipsește ConnectionStrings:ServiceBus. Porniți emulatorul (docker compose up) sau setați-l în configurație.")));
builder.Services.AddServiceBusEventSender(builder.Configuration);

builder.Services.AddServiceBusEventListener()
    .AddHandler<ReservationConfirmedEvent, ReservationConfirmedHandler>()
    .AddHandler<ApprovalRequestedEvent, ApprovalRequestedHandler>();

builder.Services.AddHostedService<UsageEventsWorker>();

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
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "StudySpaces.Usage.Api v1"));
    app.MapDevClock();
}
else
{
    app.UseHttpsRedirection();
}

app.MapCheckIns();

app.Run();
