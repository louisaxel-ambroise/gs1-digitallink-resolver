using Goto.Controllers.Results;
using Goto.IntegrationTests.Setup;
using System.Net;

namespace Goto.IntegrationTests;

[TestClass]
public sealed class InsightsTests : HttpIntegrationTest
{
    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // TODO: arrange database
    }

    [TestInitialize]
    public void TestInitialize()
    {
        Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
    }

    [TestMethod]
    public async Task ShouldReturnASuccessStatusCode()
    {
        Client.DefaultRequestHeaders.Add("X-Api-Key", Application.ApiKey);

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
        Client.DefaultRequestHeaders.Add("X-Api-Key", Application.ApiKey);
     
        var result = await Client.GetAsync("api/insights/01/05414196535263", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<InsightSummaryResult>(CancellationToken.None);

        Assert.IsNotNull(content);
        Assert.AreEqual(0, content.Count);
        Assert.IsEmpty(content.Data);
    }
}
