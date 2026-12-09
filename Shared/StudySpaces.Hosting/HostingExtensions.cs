using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace StudySpaces.Hosting;

/// <summary>Înregistrările comune ale celor trei API-uri.</summary>
public static class HostingExtensions
{
    /// <summary>Secțiunea din configurație cu adresele de la care interfața poate apela API-ul.</summary>
    public const string CorsOriginsSection = "Cors:AllowedOrigins";

    /// <summary>
    /// Ceasul aplicației: <see cref="AdjustableClock"/> în dezvoltare (setat din interfață), ceasul sistemului altfel.
    /// Trebuie apelat ÎNAINTE de <c>AddServiceBusEventSender</c>, care înregistrează ceasul sistemului doar dacă lipsește.
    /// </summary>
    public static IServiceCollection AddClock(this IServiceCollection services, IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
        {
            services.AddSingleton<AdjustableClock>();
            services.AddSingleton<TimeProvider>(provider => provider.GetRequiredService<AdjustableClock>());
        }
        else
        {
            services.AddSingleton(TimeProvider.System);
        }

        return services;
    }

    /// <summary>Permite interfața (alt port, deci altă origine) să apeleze API-ul din browser.</summary>
    public static IServiceCollection AddUiCors(this IServiceCollection services, IConfiguration configuration)
    {
        string[] origins = configuration.GetSection(CorsOriginsSection).Get<string[]>() ?? [];

        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

        return services;
    }
}
