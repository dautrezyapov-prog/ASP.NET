using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PromoCodeFactory.DataAccess;

/// <summary>
/// Design-time фабрика контекста. Используется утилитами <c>dotnet ef</c> при генерации
/// и применении миграций (Code First) без запуска всего приложения.
/// Провайдер по умолчанию - PostgreSQL (образ, развернутый через docker-compose).
/// </summary>
public sealed class PromoCodeFactoryDbContextFactory : IDesignTimeDbContextFactory<PromoCodeFactoryDbContext>
{
    public PromoCodeFactoryDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PromocodeFactoryDb")
            ?? DependencyInjection.DefaultPostgresConnectionString;

        var options = new DbContextOptionsBuilder<PromoCodeFactoryDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new PromoCodeFactoryDbContext(options);
    }
}