using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace StudySpaces.Reservations.Data;



public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReservationsData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ReservationsContext>(options => options.UseSqlServer(connectionString));
        return services;
    }
}
