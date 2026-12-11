# GOTO - GS1 Digital Link Resolver API

Goto is an HTTP API that conforms to the GS1 Digital Link Resolver Specification, enabling resolution of GS1 Digital Links into context-specific resources such as product information, traceability data and digital experiences.

This project provides a standards-compliant resolver that parses GS1 Digital Links, applies resolution rules, and returns appropriate responses based on client context, link type, and configuration.

## Features

- Conforms to the GS1 Digital Link Resolver Specification
- Handles uncompressed/partially compressed/fully compressed AIs
- Performs validation of GS1 AIs (Check Digit, GCP, etc.)

## Installation

The resolver can be setup in seconds by running these 4 commands:

```
git clone -b main https://github.com/louisaxel-ambroise/gs1-digitallink-resolver && cd gs1-digitallink-resolver
dotnet ef database update --configuration=release --project ./Goto/
dotnet run --configuration=release --no-build --project ./Goto/ -- apikey create YourKey * cd6ef0036f69172f628003b89801d24d
dotnet run --configuration=release --no-build --project ./Goto --urls=https://*:7111
```

## Live demo

The resolver is deployed at the URL https://id.goto.it.com/

There is an active API Key for any company prefix (*): `b3c399a0d1ff8159c409bddb1de5ff66`

It's free to use for testing, so don't hesitate to give it a try!

There is also a [Postman Workspace](https://www.postman.com/fastnt-epcis/goto-gs1-digitallink-resolver/overview) with API request examples that you can try for a quick look at its capabilities.

## Features

These are the main features of GOTO Digital Link resolver:
- Register an anchor and setup redirections for DigitalLinks
- Resolve a GS1 DigitalLink (compressed/uncompressed, also handles legacy compression feature)
- Get insights for a DigitalLink: number of resolutions, result and available links

## API overview

### Register a DigitalLink

The registration of links for a DigitalLink is made in 2 steps:
	- Register the anchor and provide basic information
	- Add one or more links on the anchor

Registeration of an Anchor:

```sh
curl -X POST "https://id.goto.it.com/api/anchors" -H "Content-Type: application/json" -H "X-Api-Key: {your_api_key}" -d '{
  "prefix": "/01/09506000134352",
  "description": {
	"en": "My product description",
	"fr": "Description de mon produit"
  }
}'
```

Add a link to an anchor:

Obtain the anchor ID from the authenticated `GET /api/anchors` response after registration.

```sh
curl -X POST "https://id.goto.it.com/api/anchors/{anchor_id}/links" -H "Content-Type: application/json" -H "X-Api-Key: {your_api_key}" -d '{
  "type": "gs1:pip",
  "redirectUrl": "https://goto.it.com/en/{01}",
  "title": "My product information page",
  "languages": [ "en" ],
  "mediaType": "text/html",
  "isDefault": true
}'
```

The redirectUrl can follow the [UriTemplate](https://www.rfc-editor.org/rfc/rfc6570) specification, using either the AI code (digit only - 01, 10, ..) or short code (gtin, lot, ...)
The active from/to dates can be specified in the request if the link has an expiration date.

### Resolve a DigitalLink

The resolution of a DigitalLink is achieved by making a GET request on the root path followed by the DigitalLink (compressed or not)

```sh
curl -X GET "https://id.goto.it.com/01/09506000134352" -H "Content-Type: application/json" -H "Accept-Language: en-GB"
```

The API supports the `linkType` parameter to redirect to the appropriate redirection, and matches the Accept-Language header based on best effort.

Default and uniquely matched link-type resolutions return HTTP 307. Ambiguous link-type resolutions return HTTP 300. Request `?linkType=linkset`, `?linkType=all`, or `Accept: application/linkset+json` for the linkset JSON representation.

To resolve links at a historical instant, supply `X-Request-Date` with an ISO 8601 date/time and timezone. Link validity includes both the start and end instants. Malformed dates and dates in the future return HTTP 400; omitting the header uses the current request time. Deactivation retains earlier link history.

Use `X-Request-Tracking: bypass` or `X-Request-Tracking: notrack` to suppress insights for a resolution request.

### Get insights for a DigitalLink

Tracked resolutions are recorded asynchronously. Use an API key to retrieve summaries from `GET /api/insights` or details for a canonical, uncompressed DigitalLink:

```sh
curl -X GET "https://id.goto.it.com/api/insights/01/09506000134352" -H "Accept: application/json" -H "X-Api-Key: {your_api_key}"
```

Details include the original request URL, response status, link count, request headers, historical request date, and actual recording date. Classified insights are scoped to the API key's company prefix; wildcard keys can view all prefixes. Unclassified records are currently visible to all authenticated prefixes. There is no `days` query filter.

## Integration testing

`Goto.IntegrationTests` runs the real HTTP application in process using `WebApplicationFactory`, production DigitalLinkToolkit definitions, SQLite migrations, API-key authentication, and the background insights consumer. Every test gets its own temporary database and test-only keys; no developer database, live resolver, or redirect destination is contacted.

The suite covers:
- Registration, updates, deactivation, persistence, authentication, tenant isolation, and invalid requests.
- Default/link-type/linkset resolution, HTTP headers and JSON contracts, language/media preferences, and qualifier fallback.
- Fixed uncompressed, partially/fully compressed, and legacy `eh`/`ex` vectors, plus invalid AIs and malformed compression.
- Historical validity boundaries, timezone equivalence, request-clock isolation, scheduled starts, and retained history.
- Asynchronous insights counts/details, canonical grouping, tenant isolation, and both tracking-bypass headers.

Run it in Visual Studio Test Explorer or from the repository root with the .NET SDK matching `Directory.Build.props`:

```powershell
dotnet test .\Goto.IntegrationTests\Goto.IntegrationTests.csproj
```

The project is included in `Goto.Resolver.slnx`, so the existing solution-level CI test command discovers it. Tests run in parallel with isolated hosts/databases; insight assertions poll for persisted records with a bounded deadline rather than sleeping for a fixed duration.

## Authors

External contributions on this EPCIS repository are welcome from anyone. You can also open new issues if you encounter any bug or require new functionalities. We'll gladly try to cover your needs if it add value to the project!

This project was created an is primarily maintained by [Louis-Axel Ambroise](https://github.com/louisaxel-ambroise).

## License

This project is licensed under the MIT License

## Disclaimer

GS1 is a registered trademark of GS1 AISBL.
This project is an independent implementation and is not affiliated with or endorsed by GS1 unless otherwise stated.