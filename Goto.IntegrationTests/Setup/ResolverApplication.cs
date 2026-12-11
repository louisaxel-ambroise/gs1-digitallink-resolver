using Goto.Services.Data;
using Goto.Services.Data.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Cryptography;
using System.Text;

namespace Goto.IntegrationTests.Setup;

internal sealed class ResolverApplication : WebApplicationFactory<Program>
{
    private readonly string _executionId = Guid.NewGuid().ToString();

    public string DatabasePath => Path.Combine(Path.GetTempPath(), $"goto-integration-{_executionId}.db");
    public string ApiKey => _executionId;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Sqlite", $"Data Source={DatabasePath};Pooling=False");
    }

    internal HttpClient CreateApiClient(string? apiKey)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
            BaseAddress = new Uri("https://test.goto.it.com")
        });

        return client;
    }

    internal async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<Context>();
        await context.Database.MigrateAsync();
        await context.SaveChangesAsync();
    }

    private static ApiKey Key(string key, string prefix, DateTimeOffset from, DateTimeOffset until) => new()
    {
        Name = $"integration-{prefix}-{from:dd-MM-yy_HH-mm}",
        Secret = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(key))),
        CompanyPrefix = prefix,
        BeginValidityDate = from,
        EndValidityDate = until
    };

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        File.Delete(DatabasePath);
        File.Delete(DatabasePath + "-wal");
        File.Delete(DatabasePath + "-shm");
    }

    internal async Task SeedAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<Context>();
        var now = DateTimeOffset.UtcNow;
        context.AddRange(Key(ApiKey, "5414195", now.AddDays(-1), now.AddDays(1)));

        await context.SaveChangesAsync();
    }
}
