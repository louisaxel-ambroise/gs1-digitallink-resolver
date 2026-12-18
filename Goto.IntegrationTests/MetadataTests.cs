using Goto.Controllers.Results;
using Goto.IntegrationTests.Setup;
using System.Net;

namespace Goto.IntegrationTests;

[TestClass]
public sealed class MetadataTests : HttpIntegrationTest
{
    [TestMethod]
    public async Task ShouldReturnStatusCodeOK()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
    }

    [TestMethod]
    public async Task ResolverRootShouldHaveCorrectValue()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<MetadataResult>(CancellationToken.None);

        Assert.AreEqual($"{Client.BaseAddress?.Scheme}://{Client.BaseAddress?.Host}", content?.ResolverRoot);
    }

    [TestMethod]
    public async Task SupportedPrimaryKeysShouldBeAll()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<MetadataResult>(CancellationToken.None);

        Assert.AreSequenceEqual(["all"], content?.SupportedPrimaryKeys);
    }

    [TestMethod]
    public async Task LinkTypeDefaultCanBeLinksetShouldBeTrue()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<MetadataResult>(CancellationToken.None);

        Assert.IsTrue(content?.LinkTypeDefaultCanBeLinkset);
    }

    [TestMethod]
    public async Task NameShouldContainNameAndVersion()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<MetadataResult>(CancellationToken.None);

        Assert.AreSequenceEqual("GOTO v1.0.0", content?.Name);
    }

    [TestMethod]
    public async Task JsonLdContextLocationShouldContainCorrectUrl()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<MetadataResult>(CancellationToken.None);

        Assert.AreSequenceEqual("https://ref.gs1.org/standards/resolver/linkset-context", content?.JsonLdContextLocation);
    }

    [TestMethod]
    public async Task ContactShouldContainCorrectValue()
    {
        var result = await Client.GetAsync(".well-known/gs1resolver", CancellationToken.None);
        var content = await result.Content.ReadFromJsonAsync<MetadataResult>(CancellationToken.None);

        Assert.AreSequenceEqual("GOTO", content?.Contact.Fn);
    }
}