using FixItHub.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FixItHub.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbFile = Path.Combine(Path.GetTempPath(), $"fixithub_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DatabaseProvider"] = "Sqlite",
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbFile}",
                ["Jwt:Key"] = "FixItHub_IntegrationTest_SecretKey_MinLength32!",
                ["Jwt:Issuer"] = "FixItHub",
                ["Jwt:Audience"] = "FixItHubClient",
                ["Seed:CoordinatorPassword"] = "Coord@1234!",
                ["Seed:TechnicianPassword"] = "Tech@1234!",
                ["Seed:ResidentPassword"] = "Resident@1234!"
            });
        });

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={_dbFile}", sql => sql.MigrationsAssembly("FixItHub.Infrastructure")));
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new Task DisposeAsync()
    {
        if (File.Exists(_dbFile))
        {
            try { File.Delete(_dbFile); } catch { }
        }
        return base.DisposeAsync().AsTask();
    }
}
