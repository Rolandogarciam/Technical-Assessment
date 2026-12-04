using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Northgate.Persistence;

/// <summary>Wires MongoDB storage (EF Core provider, sequences, schema) into a host.</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>Registers the Mongo client and database, <see cref="NorthgateDbContext"/> and <see cref="SequenceGenerator"/>,
    /// bound to the <c>Mongo</c> configuration section.</summary>
    public static IServiceCollection AddNorthgatePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MongoOptions>(configuration.GetSection(MongoOptions.Section));
        services.AddSingleton<IMongoClient>(sp => new MongoClient(sp.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoOptions>>().Value.Database));
        services.AddDbContext<NorthgateDbContext>((sp, options) =>
            options.UseMongoDB(sp.GetRequiredService<IMongoClient>(), sp.GetRequiredService<IOptions<MongoOptions>>().Value.Database));
        services.AddSingleton<SequenceGenerator>();
        return services;
    }

    /// <summary>Creates indexes and runs additive backfills; idempotent, call once at startup.</summary>
    public static Task EnsureNorthgateSchemaAsync(this IServiceProvider services) =>
        MongoSchema.EnsureAsync(services.GetRequiredService<IMongoDatabase>());
}
