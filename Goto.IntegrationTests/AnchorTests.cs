using AngleSharp.Io;
using Goto.Controllers.Requests;
using Goto.Controllers.Results;
using Goto.IntegrationTests.Setup;
using Goto.Services.Data;
using Goto.Services.Data.Entities;
using Microsoft.Extensions.DependencyInjection;
using Sqids;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Goto.IntegrationTests;

public static class AnchorTests
{
    [TestClass]
    public sealed class Authorization : HttpIntegrationTest
    {
        [TestMethod]
        [DataRow(null)]
        [DataRow("ThisIsAnInvalidApiKey")]
        public async Task ShouldReturnUnauthorizedWhenApiKeyNotSetOrUnknown(string? apiKey)
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
            var result = await Client.GetAsync("api/anchors", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnUnauthorizedWhenApiKeyIsExpired()
        {
            await Application.SeedAsync(TestData.Key("expiredKey", "541414", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(-1)));
            Client.DefaultRequestHeaders.Add("X-Api-Key", "expiredKey");

            var result = await Client.GetAsync("api/anchors", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnSuccessfulStatusCodeWhenApiKeyIsValid()
        {
            await Application.SeedAsync(TestData.Key("validKey", "541414", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey");

            var result = await Client.GetAsync("api/anchors", CancellationToken.None);

            Assert.IsTrue(result.IsSuccessStatusCode);
        }
    }

    [TestClass]
    public sealed class ListAnchors : HttpIntegrationTest
    {
        [TestInitialize]
        public async Task TestSetup()
        {
            await Application.SeedAsync(TestData.Key("validKey5414195", "5414195", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Key("validKey5414194", "5414194", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Anchor("01/05414195535264", "5414195", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));
            await Application.SeedAsync(TestData.Anchor("01/05414196535263", "5414196", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-2)));
            
            Client.DefaultRequestHeaders.Accept.Add(new ("application/json"));
        }

        [TestMethod]
        public async Task ShouldListAvailableAnchorsForCompanyPrefix()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");
            var result = await Client.GetFromJsonAsync<AnchorListResult>("api/anchors", CancellationToken.None);

            Assert.IsNotNull(result);
            var anchor = Assert.ContainsSingle(result.Anchors);
            Assert.AreEqual("01/05414195535264", anchor.Prefix);
            Assert.AreEqual("5414195", anchor.CompanyPrefix);
        }

        [TestMethod]
        public async Task ShouldReturnEmptyListWhenNoAnchorsConfiguredForCompanyPrefix()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414194");
            var result = await Client.GetFromJsonAsync<AnchorListResult>("api/anchors", CancellationToken.None);

            Assert.IsNotNull(result);
            Assert.IsEmpty(result.Anchors);
        }
    }

    [TestClass]
    public sealed class CreateAnchor : HttpIntegrationTest
    {
        [TestInitialize]
        public async Task TestSetup()
        {
            await Application.SeedAsync(TestData.Key("validKey5414195", "5414195", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Key("validKey5414194", "5414194", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));

            Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        }

        [TestMethod]
        public async Task ShouldStoreTheAnchor()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");
            var request = new AddAnchorRequest
            {
                Description = new Dictionary<string, string> { { "en", "My product" } },
                Prefix = "01/05414195535264"
            };
            await Client.PostAsync("api/anchors", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), CancellationToken.None);

            var anchors = Application.Context().Set<Anchor>().ToList();
            var anchor = Assert.ContainsSingle(anchors);
            Assert.AreEqual("01/05414195535264", anchor.Prefix);
        }

        [TestMethod]
        public async Task ShouldReturnStatusCodeConflictIfSameAnchorIsAlreadyConfigured()
        {
            await Application.SeedAsync(TestData.Anchor("01/05414195535264", "5414195", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");

            var request = new AddAnchorRequest
            {
                Description = new Dictionary<string, string> { { "en", "My product" } },
                Prefix = "01/05414195535264"
            };
            
            var result = await Client.PostAsync("api/anchors", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Conflict, result.StatusCode);
        }
    }

    [TestClass]
    public sealed class GetAnchorDetail : HttpIntegrationTest
    {
        public string? AnchorKey { get; set; }

        [TestInitialize]
        public async Task TestSetup()
        {
            await Application.SeedAsync(TestData.Key("validKey5414195", "5414195", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Key("validKey5414194", "5414194", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Anchor("01/05414195535264", "5414195", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var encoder = Application.Services.GetRequiredService<SqidsEncoder<int>>();
            AnchorKey = encoder.Encode(Application.Context().Set<Anchor>().Single().Id);

            Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenAnchorDoesNotExist()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414194");

            var result = await Client.GetAsync($"api/anchors/{AnchorKey}", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnTheAnchorDetails()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");

            var result = await Client.GetFromJsonAsync<AnchorDetailResult>($"api/anchors/{AnchorKey}", CancellationToken.None);

            Assert.IsNotNull(result);
            Assert.AreEqual("01/05414195535264", result.Prefix);
            var link = Assert.ContainsSingle(result.Links);
            Assert.AreEqual("gs1:pip", link.LinkType);
        }
    }

    [TestClass]
    public sealed class CleanAnchor : HttpIntegrationTest
    {
        public string? AnchorKey { get; set; }

        [TestInitialize]
        public async Task TestSetup()
        {
            await Application.SeedAsync(TestData.Key("validKey5414195", "5414195", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Key("validKey5414194", "5414194", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Anchor("01/05414195535264", "5414195", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var encoder = Application.Services.GetRequiredService<SqidsEncoder<int>>();
            AnchorKey = encoder.Encode(Application.Context().Set<Anchor>().Single().Id);

            Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenAnchorDoesNotExist()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414194");

            var result = await Client.DeleteAsync($"api/anchors/{AnchorKey}", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnNoContentWhenAnchorExists()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");

            var result = await Client.DeleteAsync($"api/anchors/{AnchorKey}", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldUpdateLinksAvailabilityDate()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");

            await Client.DeleteAsync($"api/anchors/{AnchorKey}", CancellationToken.None);

            var anchor = Application.Context().Set<Anchor>().Single();
            Assert.IsTrue(anchor.Links.All(l => l.ActiveUntil <= DateTimeOffset.UtcNow));
        }
    }

    [TestClass]
    public sealed class AddAnchorLink : HttpIntegrationTest
    {
        public string? AnchorKey { get; set; }

        [TestInitialize]
        public async Task TestSetup()
        {
            await Application.SeedAsync(TestData.Key("validKey5414195", "5414195", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Key("validKey5414194", "5414194", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Anchor("01/05414195535264", "5414195", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var encoder = Application.Services.GetRequiredService<SqidsEncoder<int>>();
            AnchorKey = encoder.Encode(Application.Context().Set<Anchor>().Single().Id);

            Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        }

        [TestMethod]
        public async Task ShouldReturnNotFoundWhenAnchorDoesNotExist()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414194");
            var request = new AddAnchorLinkRequest
            {
                IsDefault = false,
                Languages = ["en"],
                MediaType = "text/html",
                RedirectUrl = "https://example.com",
                Title = "My test link",
                Type = "gs1:epil"
            };

            var result = await Client.PostAsync($"api/anchors/{AnchorKey}/links", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NotFound, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldReturnCreatedStatusCode()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");
            var request = new AddAnchorLinkRequest
            {
                IsDefault = false,
                Languages = ["en"],
                MediaType = "text/html",
                RedirectUrl = "https://example.com",
                Title = "My test link",
                Type = "gs1:epil"
            };

            var result = await Client.PostAsync($"api/anchors/{AnchorKey}/links", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.Created, result.StatusCode);
        }

        [TestMethod]
        public async Task ShouldStoreTheLink()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");
            var request = new AddAnchorLinkRequest
            {
                IsDefault = false,
                Languages = ["en"],
                MediaType = "text/html",
                RedirectUrl = "https://example.com",
                Title = "My test link",
                Type = "gs1:epil"
            };

            await Client.PostAsync($"api/anchors/{AnchorKey}/links", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), CancellationToken.None);

            var anchor = Application.Context().Set<Anchor>().Single();
            var link = Assert.ContainsSingle(anchor.Links.Where(l => l.LinkType == LinkType.Parse("gs1:epil")));
            Assert.AreEqual("https://example.com", link.RedirectUrl);
            Assert.AreEqual("My test link", link.Title);
            Assert.AreEqual(new("en"), link.Language);
        }

        [TestMethod]
        public async Task ShouldStoreOneLinkPerLanguage()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");
            var request = new AddAnchorLinkRequest
            {
                IsDefault = false,
                Languages = ["en", "fr", "de"],
                MediaType = "text/html",
                RedirectUrl = "https://example.com",
                Title = "My test link",
                Type = "gs1:epil"
            };

            await Client.PostAsync($"api/anchors/{AnchorKey}/links", new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"), CancellationToken.None);

            var anchor = Application.Context().Set<Anchor>().Single();
            Assert.AreEqual(3, anchor.Links.Count(l => l.LinkType == LinkType.Parse("gs1:epil")));
        }
    }

    [TestClass]
    public sealed class RemoveAnchorLink : HttpIntegrationTest
    {
        public string? AnchorKey { get; set; }
        public string? LinkId { get; set; }

        [TestInitialize]
        public async Task TestSetup()
        {
            await Application.SeedAsync(TestData.Key("validKey5414195", "5414195", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Key("validKey5414194", "5414194", DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1)));
            await Application.SeedAsync(TestData.Anchor("01/05414195535264", "5414195", "gs1:pip", DateTimeOffset.UtcNow.AddDays(-1)));

            var encoder = Application.Services.GetRequiredService<SqidsEncoder<int>>();
            AnchorKey = encoder.Encode(Application.Context().Set<Anchor>().Single().Id);
            LinkId = encoder.Encode(Application.Context().Set<Anchor>().Single().Id, Application.Context().Set<Anchor>().Single().Links.Single().Id);

            Client.DefaultRequestHeaders.Accept.Add(new("application/json"));
        }

        [TestMethod]
        public async Task ItShouldReturnNoContentStatusCode()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195"); 
            
            var result = await Client.DeleteAsync($"api/anchors/{AnchorKey}/links/{LinkId}", CancellationToken.None);

            Assert.AreEqual(HttpStatusCode.NoContent, result.StatusCode);
        }

        [TestMethod]
        public async Task ItShouldDisableTheLink()
        {
            Client.DefaultRequestHeaders.Add("X-Api-Key", "validKey5414195");

            var result = await Client.DeleteAsync($"api/anchors/{AnchorKey}/links/{LinkId}", CancellationToken.None);

            var anchor = Application.Context().Set<Anchor>().Single();
            Assert.IsTrue(anchor.Links.All(l => l.ActiveUntil <= DateTimeOffset.UtcNow));
        }
    }

    internal static Context Context(this ResolverApplication application)
    {
        var scope = application.Services.CreateScope();

        return scope.ServiceProvider.GetRequiredService<Context>(); 
    }   
}