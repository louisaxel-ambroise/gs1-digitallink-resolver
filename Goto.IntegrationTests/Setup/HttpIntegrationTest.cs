namespace Goto.IntegrationTests.Setup;

public abstract class HttpIntegrationTest
{
    internal ResolverApplication Application { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        Application = new ResolverApplication();
        Client = Application.CreateApiClient(Application.ApiKey);

        await Application.InitializeAsync();
        await Application.SeedAsync();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        Client?.Dispose();
        await Application.DisposeAsync();
    }
}
