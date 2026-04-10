using CloudWms.Application.Services;
using CloudWms.Infrastructure.Persistence;
using CloudWms.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CloudWms.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCloudWmsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CloudWms") ?? "Data Source=cloudwms.db";

        services.AddDbContext<CloudWmsDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IWarehouseService, SqliteWarehouseService>();

        return services;
    }
}
