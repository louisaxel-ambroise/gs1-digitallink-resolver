using DigitalLinkToolkit.Conversion;
using Goto.Controllers.Requests;
using Goto.Services.Data.Entities;
using Goto.Infrastructure.Routing.Filters;
using Goto.Services;
using Goto.Services.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sqids;
using System.Security.Claims;
using Goto.Controllers.Results;

namespace Goto.Controllers;

[TransactionalController]
[ValidateRequest]
[Route("api/anchors")]
[Produces(MediaType.Json)]
[Authorize(AuthenticationSchemes = "ApiKey")]
public sealed class AnchorController(Context context, Clock clock, ClaimsPrincipal principal, SqidsEncoder<int> encoder)
{
    [HttpGet]
    public IActionResult ListAnchors()
    {
        var anchors = context
            .AnchorsForUser(principal)
            .OrderBy(a => a.Id)
            .Select(a => new AnchorResult
            {
                Id = encoder.Encode(a.Id),
                CompanyPrefix = a.CompanyPrefix,
                Prefix = a.Prefix,
                Description = a.Description.GetTranslations()
            });

        return new OkObjectResult(new AnchorListResult { Anchors = [.. anchors] });
    }

    [HttpPost]
    public IActionResult CreateAnchor([FromBody] AddAnchorRequest request, [FromServices] IdentifierConverter converter)
    {
        var identifier = converter.Parse(request.Prefix);
        var anchor = new Anchor
        {
            Prefix = identifier.Value,
            CompanyPrefix = principal.GetCompanyPrefix() ?? identifier.CompanyPrefix ?? throw new InvalidOperationException("Cannot infer company prefix"),
            Description = new(request.Description)
        };
        context.Add(anchor);

        return new CreatedResult();
    }

    [HttpPut("{anchorKey}")]
    public IActionResult UpdateAnchor([FromRoute] string anchorKey, [FromBody] UpdateAnchorRequest request)
    {
        var anchorId = encoder.Decode(anchorKey).Single();
        var anchor = FindAnchor(anchorId);

        anchor.Description = new(request.Description);

        return new NoContentResult();
    }

    [HttpDelete("{anchorKey}")]
    public IActionResult CleanAnchor([FromRoute] string anchorKey)
    {
        var anchorId = encoder.Decode(anchorKey).Single();
        var anchor = FindAnchor(anchorId);

        foreach (var activeLink in anchor.Links.Where(l => l.ActiveUntil >= clock.UtcNow))
        {
            activeLink.ActiveUntil = clock.UtcNow;
        }

        return new NoContentResult();
    }

    [HttpGet("{anchorKey}")]
    public IActionResult GetAnchorDetails([FromRoute] string anchorKey)
    {
        var anchorId = encoder.Decode(anchorKey).Single();
        var anchor = FindAnchor(anchorId);

        return new OkObjectResult(new AnchorDetailResult
        {
            Id = encoder.Encode(anchor.Id),
            Prefix = anchor.Prefix,
            Description = anchor.Description.GetTranslations(),
            Links = anchor.Links.OrderBy(l => l.Id)
                .Select(l => new AnchorLinkResult
                {
                    Id = encoder.Encode(anchorId, l.Id),
                    ActiveFrom = l.ActiveFrom,
                    ActiveUntil = l.ActiveUntil,
                    RedirectUrl = l.RedirectUrl,
                    Title = l.Title,
                    LinkType = l.LinkType.ToString(),
                    Language = l.Language.ToString(),
                    MediaType = l.MediaType.ToString(),
                    IsDefault = l.IsDefault
                })
        });
    }

    [HttpPost("{anchorKey}/links")]
    public IActionResult AddAnchorLink([FromRoute] string anchorKey, [FromBody] AddAnchorLinkRequest request)
    {
        var anchorId = encoder.Decode(anchorKey).Single();
        var anchor = FindAnchor(anchorId);

        anchor.Links.AddRange(request.ToAnchorLinks());

        return new CreatedResult();
    }

    [HttpDelete("{anchorKey}/links/{linkKey}")]
    public IActionResult RemoveAnchorLink([FromRoute] string anchorKey, [FromRoute] string linkKey)
    {
        var anchorId = encoder.Decode(anchorKey).Single();
        var linkIds = encoder.Decode(linkKey);

        if (linkIds.Count != 2 || linkIds[0] != anchorId)
            throw new InvalidOperationException("Invalid IDs");

        var anchor = FindAnchor(anchorId);
        var link = anchor.Links.SingleOrDefault(l => l.Id == linkIds[1]) ?? throw new NullReferenceException($"Link with ID {linkIds[1]} not found");

        link.SetUnavailabilityDate(clock.UtcNow);

        return new NoContentResult();
    }

    private Anchor FindAnchor(int anchorId)
    {
        return context.AnchorsForUser(principal).FirstOrDefault(a => a.Id == anchorId) ?? throw new NullReferenceException($"Anchor with ID {anchorId} not found");
    }
}
