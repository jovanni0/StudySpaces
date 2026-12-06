using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudySpaces.Reservations.Data.Queries;
using StudySpaces.Reservations.Data.Repositories;
using StudySpaces.Reservations.Domain.Repositories;

namespace StudySpaces.Reservations.Data;



public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReservationsData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ReservationsContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<ISpacesRepository, SpacesRepository>();
        services.AddScoped<IBlockedStudentsRepository, BlockedStudentsRepository>();
        services.AddScoped<IReservationsRepository, ReservationsRepository>();
        services.AddScoped<IReservationsQuery, ReservationsQuery>();
        return services;
    }
}
