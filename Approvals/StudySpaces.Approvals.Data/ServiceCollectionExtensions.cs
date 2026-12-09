using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudySpaces.Approvals.Data.Repositories;
using StudySpaces.Approvals.Domain.Repositories;

namespace StudySpaces.Approvals.Data;


public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApprovalsData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ApprovalContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IApprovalRequestsRepository, ApprovalRequestsRepository>();
        return services;
    }
}
