using Account.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AccountApi.Extensions;

public static class DataBaseExtensions
{
    public static IServiceCollection AddPostgresDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration["DbConfig:ConnectionString"];
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString,
            "Database connection string configuration is missing or empty.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, postgres => postgres.CommandTimeout(30)));
        services.AddHealthChecks().AddNpgSql(connectionString, name: "postgres");
        return services;
    }
}
