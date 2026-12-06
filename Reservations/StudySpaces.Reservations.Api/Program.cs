using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Options;
using StudySpaces.Contracts.Events;
using StudySpaces.Events.ServiceBus;
using StudySpaces.Reservations.Api.Endpoints;
using StudySpaces.Reservations.Api.Messaging;
using StudySpaces.Reservations.Api.Options;
using StudySpaces.Reservations.Data;
using StudySpaces.Reservations.Domain.Workflows;



WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddReservationsData(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Lipsește ConnectionStrings:DefaultConnection. Setați-l cu dotnet user-secrets (vezi README)."));

builder.Services
    .AddOptions<ReservationPolicyOptions>()
    .Bind(builder.Configuration.GetSection(ReservationPolicyOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(services =>
    services.GetRequiredService<IOptions<ReservationPolicyOptions>>().Value.ToPolicy());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CreateReservationWorkflow>();

builder.Services.AddAzureClients(azure => azure.AddServiceBusClient(
    builder.Configuration.GetConnectionString("ServiceBus")
    ?? throw new InvalidOperationException(
        "Lipsește ConnectionStrings:ServiceBus. Porniți emulatorul (docker compose up) sau setați-l în configurație.")));
builder.Services.AddServiceBusEventSender(builder.Configuration);

builder.Services.AddServiceBusEventListener()
    .AddHandler<ApprovalRequestedEvent, ApprovalRequestedHandler>()
    .AddHandler<ReservationConfirmedEvent, ReservationConfirmedHandler>()
    .AddHandler<CheckedInEvent, CheckedInHandler>();

builder.Services.AddHostedService<ReservationsEventsWorker>();

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.RespectNullableAnnotations = true);
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);

builder.Services.AddOpenApi();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.MapDevEvents();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "StudySpaces.Reservations.Api v1"));
}

app.MapReservations();
app.MapSpaces();

app.Run();
