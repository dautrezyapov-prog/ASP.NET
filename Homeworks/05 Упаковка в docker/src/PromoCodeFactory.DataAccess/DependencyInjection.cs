using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PromoCodeFactory.Core.Abstractions.Repositories;
using PromoCodeFactory.Core.Domain.Administration;
using PromoCodeFactory.Core.Domain.PromoCodeManagement;
using PromoCodeFactory.DataAccess.Repositories;

namespace PromoCodeFactory.DataAccess;

public static class DependencyInjection
{
    public const string PostgresProviderName = "Postgres";
    public const string SqliteProviderName = "Sqlite";

    /// <summary>
    /// Строка подключения к локально развернутому в Docker образу PostgreSQL
    /// (сервис promocode-factory-db из docker-compose.yaml).
    /// </summary>
    public const string DefaultPostgresConnectionString =
        "Host=localhost;Port=5432;Database=promocode_factory_db;Username=postgres;Password=postgres";

    public static void AddEfDataAccess(this IServiceCollection services)
    {
        services.AddDbContext<PromoCodeFactoryDbContext>((sp, builder) =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();

            var connectionString = configuration.GetConnectionString("PromocodeFactoryDb")
                ?? DefaultPostgresConnectionString;

            var provider = configuration["Database:Provider"];
            if (string.IsNullOrWhiteSpace(provider))
                provider = DetectProvider(connectionString);

            if (IsPostgres(provider))
                builder.UseNpgsql(connectionString);
            else
                builder.UseSqlite(connectionString);
        });

        services.AddScoped<IRepository<Employee>, EmployeeEfRepository>();
        services.AddScoped<IRepository<Role>, EfRepository<Role>>();
        services.AddScoped<IRepository<Customer>, CustomerEfRepository>();
        services.AddScoped<IRepository<Partner>, PartnerEfRepository>();
        services.AddScoped<IRepository<PartnerPromoCodeLimit>, EfRepository<PartnerPromoCodeLimit>>();
        services.AddScoped<IRepository<PromoCode>, PromoCodeEfRepository>();
        services.AddScoped<IRepository<Preference>, EfRepository<Preference>>();
        services.AddScoped<IRepository<CustomerPromoCode>, EfRepository<CustomerPromoCode>>();
    }

    /// <summary>
    /// Если провайдер не задан явно (<c>Database:Provider</c>), определяем его по строке подключения:
    /// Npgsql-строки содержат <c>Host=</c>/<c>Server=</c>, sqlite-строка - <c>Filename=</c>/<c>Data Source=</c>.
    /// </summary>
    private static string DetectProvider(string connectionString)
    {
        return connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase)
               || connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase)
            ? PostgresProviderName
            : SqliteProviderName;
    }

    private static bool IsPostgres(string provider)
    {
        return provider.Equals(PostgresProviderName, StringComparison.OrdinalIgnoreCase)
               || provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase)
               || provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase);
    }
}
