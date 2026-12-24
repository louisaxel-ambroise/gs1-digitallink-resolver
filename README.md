# GOTO - GS1 Digital Link Resolver API

[![Last Commit (develop)](https://img.shields.io/github/last-commit/louisaxel-ambroise/gs1-digitallink-resolver/main.svg?logo=github)](https://github.com/louisaxel-ambroise/gs1-digitallink-resolver/commits/main)
[![Codacy Badge](https://app.codacy.com/project/badge/Grade/4d3c1d7285054e2e91477d88414f74d1)](https://app.codacy.com/gh/louisaxel-ambroise/gs1-digitallink-resolver/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_grade)
[![Codacy Badge](https://app.codacy.com/project/badge/Coverage/4d3c1d7285054e2e91477d88414f74d1)](https://app.codacy.com/gh/louisaxel-ambroise/gs1-digitallink-resolver/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_coverage)
[![.NET](https://github.com/louisaxel-ambroise/gs1-digitallink-resolver/actions/workflows/dotnet.yml/badge.svg)](https://github.com/louisaxel-ambroise/gs1-digitallink-resolver/actions/workflows/dotnet.yml)

Goto is an HTTP API that conforms to the GS1 Digital Link Resolver Specification, enabling resolution of GS1 Digital Links into context-specific resources such as product information, traceability data and digital experiences.

This project provides a standards-compliant resolver that parses GS1 Digital Links, applies resolution rules, and returns appropriate responses based on client context, link type, and configuration.

## Features

- Conforms to the GS1 Digital Link Resolver Specification, and successfully passes the GS1 Test Suite with 100% success rate
- Supports all known Primary Key AIs to date, and handles uncompressed/partially compressed/fully compressed AIs
- Performs validation of GS1 AIs (Check Digit, GCP, etc.)

## Installation

The resolver can be setup in seconds by running these 4 commands:

```
git clone -b main https://github.com/louisaxel-ambroise/gs1-digitallink-resolver && cd gs1-digitallink-resolver
dotnet ef database update --configuration=release --project ./src/Goto/
dotnet run --configuration=release --no-build --project ./src/Goto/ -- apikey create YourKey \* cd6ef0036f69172f628003b89801d24d
dotnet run --configuration=release --no-build --project ./src/Goto --urls=http://*:5259
```

Alternatively, build and run the resolver with Docker Compose:

```sh
git clone -b main https://github.com/louisaxel-ambroise/gs1-digitallink-resolver && cd gs1-digitallink-resolver
docker compose up --build
```

In both cases, the resolver is available at http://localhost:5259 and a default API key is created (`cd6ef0036f69172f628003b89801d24d`).

## Live demo

The resolver is deployed at the URL https://id.goto.it.com/

There is an active API Key for any company prefix (*): `cd6ef0036f69172f628003b89801d24d`

It's free to use for testing, so don't hesitate to give it a try!

There is also a [Postman Workspace](https://www.postman.com/fastnt-epcis/goto-gs1-digitallink-resolver/overview) with API request examples that you can try for a quick look at its capabilities.

## Features

These are the main features of GOTO Digital Link resolver:
- Register an anchor and setup redirections for DigitalLinks
- Resolve a GS1 DigitalLink (compressed/uncompressed, also handles legacy compression feature).
- Get insights for a DigitalLink: number of resolutions, result and available links

The repository passes the test suite provided by GS1 with a score of 100%. You can execute the test and see the results by following [this link](https://ref.gs1.org/test-suites/resolver/?https%3A%2F%2Fid.goto.it.com%2F01%2F05414195535264).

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

### Get insights for a DigitalLink

Each call to the resolve endpoint is recorded and can be retrieved usign this endpoint

```sh
curl -X GET "https://id.goto.it.com/api/insights/01/09506000134352" -H "Accept: application/json"
```


## Authors

External contributions on this EPCIS repository are welcome from anyone. You can also open new issues if you encounter any bug or require new functionalities. We'll gladly try to cover your needs if it add value to the project!

This project was created an is primarily maintained by [Louis-Axel Ambroise](https://github.com/louisaxel-ambroise).

## License

This project is licensed under the MIT License

## Disclaimer

GS1 is a registered trademark of GS1 AISBL.
This project is an independent implementation and is not affiliated with or endorsed by GS1 unless otherwise stated.
