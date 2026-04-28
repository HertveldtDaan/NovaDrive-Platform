using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NovaDrive.Test.Factories;

/// <summary>
/// Web Application Factory with PostgreSQL Test Container
/// Provides a containerized database for integration testing
/// </summary>
public class PostgresTestContainerFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:latest")
        .WithDatabase("novadrivetest")
        .WithUsername("testuser")
        .WithPassword("testpassword")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        using var client = CreateClient();
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await _container.StopAsync();
        await _container.DisposeAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registration
            var descriptor = services.FirstOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<NovaDriveDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Add DbContext with test container connection string
            services.AddDbContext<NovaDriveDbContext>(options =>
            {
                options.UseNpgsql(_container.GetConnectionString());
            });
        });

        builder.UseEnvironment("Testing");
    }

    public string GetConnectionString() => _container.GetConnectionString();
}
