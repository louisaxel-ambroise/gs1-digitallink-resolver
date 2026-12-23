using System.Text.Json;

namespace Goto.IntegrationTests.Setup;

public abstract class HttpIntegrationTest
{
    internal static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    internal ResolverApplication Application { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        Application = new ResolverApplication();
        Client = Application.CreateApiClient();

        await Application.InitializeAsync();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        Client?.Dispose();
        await Application.DisposeAsync();
    }
}
