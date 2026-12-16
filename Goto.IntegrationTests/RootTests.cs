using AngleSharp.Html.Parser;
using Goto.IntegrationTests.Setup;
using System.Net;

namespace Goto.IntegrationTests;

[TestClass]
public sealed class RootTests : HttpIntegrationTest
{
    public static HtmlParser HtmlParser => new();

    [TestInitialize]
    public async Task Setup()
    {
        Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
    }

    [TestMethod]
    public async Task ShouldReturnStatusCodeOK()
    {
        var result = await Client.GetAsync("", CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
    }

    [TestMethod]
    [DataRow("fr", "ltr")]
    [DataRow("en", "ltr")]
    [DataRow("ar", "rtl")]
    public async Task ShouldSpecifyLanguageDirectionInHtmlTag(string language, string expectedDirection)
    {
        Client.DefaultRequestHeaders.Accept.Add(new("text/html"));
        Client.DefaultRequestHeaders.AcceptLanguage.Add(new(language));

        var result = await Client.GetStreamAsync("", CancellationToken.None);
        var document = HtmlParser.ParseDocument(result);
        var direction = document.QuerySelector("html")?.GetAttribute("dir");

        Assert.AreEqual(expectedDirection, direction);
    }

    [TestMethod]
    [DataRow("fr", "Votre résolveur GOTO est opérationnel !")]
    [DataRow("en", "Your GOTO resolver is up and running!")]
    [DataRow("ar", "أصبح مُحلل GOTO الخاص بك جاهزًا ويعمل!")]
    public async Task ShouldReturnAGenericHtmlPageTranslated(string language, string expectedTitle)
    {
        Client.DefaultRequestHeaders.AcceptLanguage.Add(new(language));

        var result = await Client.GetStreamAsync("", CancellationToken.None);
        var document = HtmlParser.ParseDocument(result);
        var mainTitle = document.QuerySelector(".content h1");

        Assert.AreEqual(expectedTitle, mainTitle?.TextContent);
    }
}