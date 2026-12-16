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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Sqlite", $"Data Source={DatabasePath};Pooling=False");
    }

    internal HttpClient CreateApiClient()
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

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        File.Delete(DatabasePath);
        File.Delete(DatabasePath + "-wal");
        File.Delete(DatabasePath + "-shm");
    }

    internal async Task SeedAsync(params object[] data)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<Context>();
        var now = DateTimeOffset.UtcNow;
        context.AddRange(data);

        await context.SaveChangesAsync();
    }
}

public class TestData
{
    public static ApiKey Key(string key, string prefix, DateTimeOffset from, DateTimeOffset until) => new()
    {
        Name = $"integration-{prefix}-{from:dd-MM-yy_HH-mm}",
        Secret = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(key))),
        CompanyPrefix = prefix,
        BeginValidityDate = from,
        EndValidityDate = until
    };

    internal static Insight Insight(string digitalLink, string prefix, DateTimeOffset recordDate) => new()
    {
        Accept = "text/html",
        AcceptLanguage = "en-GB",
        CompanyPrefix = prefix,
        DigitalLink = digitalLink,
        LinkCount = 2,
        RecordDate = recordDate,
        RequestDate = DateTimeOffset.UtcNow,
        Url = "https://test.goto.it.com/" + digitalLink,
        StatusCode = 303
    };

    internal static Anchor Anchor(string prefix, string companyPrefix, string linkType, DateTimeOffset activeFrom)
    {
        return new Anchor
        {
            CompanyPrefix = companyPrefix,
            Description = new L10nText(new() { { "fr", "Test product" } }),
            Prefix = prefix,
            Links = [ new AnchorLink() 
                {
                    ActiveFrom = activeFrom,
                    ActiveUntil = DateTimeOffset.MaxValue,
                    Language = new("en"),
                    LinkType = new(linkType),
                    MediaType = new("text/html"),
                    RedirectUrl = "https://test.com/{01}",
                    Title = "Test",
                    IsDefault = true
                }
            ]
        };
    }
}
