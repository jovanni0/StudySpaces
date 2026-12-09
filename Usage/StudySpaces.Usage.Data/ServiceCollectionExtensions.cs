using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudySpaces.Usage.Data.Queries;
using StudySpaces.Usage.Data.Repositories;
using StudySpaces.Usage.Domain.Repositories;

namespace StudySpaces.Usage.Data;



public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUsageData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<UsageContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<AttendanceQuery>();
        return services;
    }
}
