using EphemeralMongo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Northgate.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);
    public const string Agent = "maria.lopez";

    private IMongoRunner? _mongo;

    public FakeTimeProvider Clock { get; } = new(Now);

    public async Task InitializeAsync() => _mongo = await MongoRunner.RunAsync(new MongoRunnerOptions { UseSingleNodeReplicaSet = false });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Mongo:ConnectionString", _mongo!.ConnectionString);
        builder.UseSetting("Mongo:Database", $"northgate-tests-{Guid.NewGuid():N}");
        builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("X-Agent-Id", Agent);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        _mongo?.Dispose();
    }
}
