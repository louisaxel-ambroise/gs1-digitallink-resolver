using AngleSharp.Html.Parser;
using Goto.IntegrationTests.Setup;
using System.Net;

namespace Goto.IntegrationTests;

public static class ResolverTests
{
    [TestClass]
    public sealed class Json : HttpIntegrationTest
    {
        [TestInitialize]
        public async Task Setup()
        {
            Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        }

        [TestMethod]
        public async Task ShouldReturnASuccessStatusCode()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263?linkType=linkset", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldRedirectToConfiguredLinkIfMatchFound()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263?linkType=gs1:pip", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.TemporaryRedirect, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldRedirectToDefaultLinkIfNoLinkTypeParameter()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.TemporaryRedirect, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenNoLinkConfiguredForLinkTypeParameter()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263?linkType=gs1:epil", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenNoConfigure()
        {
            var result = await Client.GetAsync("/01/05414196535263", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenLinkIsNotAvailableYet()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(1)));

            var result = await Client.GetAsync("/01/05414196535263", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenAMoreDetailedLinkIsConfigured()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263/21/TEST", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldRedirectWhenAMoreDetailedLinkIsConfigured()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263/21/TEST", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.TemporaryRedirect, result.StatusCode);
        }
    }

    [TestClass]
    public sealed class Html : HttpIntegrationTest
    {
        public static HtmlParser HtmlParser => new();

        [TestInitialize]
        public async Task Setup()
        {
            Client.DefaultRequestHeaders.Accept.Add(new("text/html"));
        }

        [TestMethod]
        [DataRow("fr", "Ensemble de liens pour cette resource")]
        [DataRow("en", "Linkset for this resource")]
        [DataRow("ar", "مجموعة الروابط لهذا المورد")]
        public async Task ShouldReturnAnHtmlPageWithAllLinksWhenRequiringLinkset(string language, string expectedTitle)
        {
            Client.DefaultRequestHeaders.AcceptLanguage.Add(new(language));
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetStreamAsync("/01/05414196535263?linkType=linkset", CancellationToken.None);
            var content = HtmlParser.ParseDocument(result);

            Assert.AreEqual(expectedTitle, content.QuerySelector("h1")?.TextContent);
            Assert.AreEqual(2, content.QuerySelectorAll("details")?.Count);
        }

        [TestMethod]
        public async Task ShouldRedirectToConfiguredLinkIfMatchFound()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263?linkType=gs1:pip", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.TemporaryRedirect, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldRedirectToDefaultLinkIfNoLinkTypeParameter()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var result = await Client.GetAsync("/01/05414196535263", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.TemporaryRedirect, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenNoConfigure()
        {
            var result = await Client.GetAsync("/01/05414196535263", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }
    }
}
