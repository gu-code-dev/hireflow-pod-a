using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HireFlow.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public const string DefaultFallbackConnectionString =
        "Server=localhost,1433;Database=HireFlow;User Id=sa;Password=ChangeMe_123!;TrustServerCertificate=True";

    public static IServiceCollection AddHireFlowPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? DefaultFallbackConnectionString;

        services.AddDbContext<HireFlowDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(HireFlowDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3);
            }));

        return services;
    }
}