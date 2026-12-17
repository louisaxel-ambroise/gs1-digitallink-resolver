using Goto.Controllers.Results;
using Goto.IntegrationTests.Setup;
using System.Net;

namespace Goto.IntegrationTests;

[TestClass]
public sealed class InsightsTests : HttpIntegrationTest
{
    static readonly string ApiKey = Guid.NewGuid().ToString();

    [TestInitialize]
    public async Task Setup()
    {
        Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        await Application.SeedAsync(TestData.Key(ApiKey, "5414195", DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)));
    }

    [TestMethod]
    public async Task ShouldReturnASuccessStatusCode()
    {
        Client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        var result = await Client.GetAsync("api/insights/01/05414196535263", CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
    }

    [TestMethod]
    [DataRow("invalid-api-key")]
    [DataRow("")]
    [DataRow(null)]
    public async Task ShouldReturnUnauthorizedWhenApiKeyIsNotValid(string? apiKey)
    {
        Client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);

        var result = await Client.GetAsync("api/insights/01/05414196535263", CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }

    [TestMethod]
    public async Task ShouldReturnAnEmptyResultWhenDigitalLinkDoesNotExist()
    {
        Client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
     
        var result = await Client.GetAsync("api/insights/01/05414195535264", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<InsightSummaryResult>(CancellationToken.None);

        Assert.IsNotNull(content);
        Assert.AreEqual(0, content.Count);
        Assert.IsEmpty(content.Data);
    }


    [TestMethod]
    public async Task ShouldReturnInsightsSummaryWhenRecordsExist()
    {
        await Application.SeedAsync(TestData.Insight("01/05414196535263", "5414195", DateTimeOffset.UtcNow.AddDays(-1)));
        Client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        var result = await Client.GetAsync("api/insights", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<InsightSummaryResult>(JsonOptions, CancellationToken.None);

        Assert.IsNotNull(content);
        Assert.AreEqual(1, content.Count);
        Assert.HasCount(1, content.Data);
    }

    [TestMethod]
    public async Task ShouldReturnInsightsDetailsWhenRecordsExist()
    {
        await Application.SeedAsync(TestData.Insight("01/05414196535263", "5414195", DateTimeOffset.UtcNow.AddDays(-1)));
        Client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        var result = await Client.GetAsync("api/insights/01/05414196535263", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<InsightDetailResult>(JsonOptions, CancellationToken.None);

        Assert.IsNotNull(content);
        Assert.AreEqual(1, content.Count);
        Assert.HasCount(1, content.Data);
    }
}
