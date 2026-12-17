# TuyaERP modernization workspace

This workspace contains the legacy Oracle Forms/Reports files under `court/` and a new ASP.NET Core foundation alongside them.

## New solutions

- `ERP.Backend/ERP.Backend.sln`: API, application, domain, and infrastructure projects.
- `ERP.Frontend/ERP.Frontend.sln`: Razor Pages web application.
- `ERP.Tests/ERP.Tests.sln`: reserved for automated test projects after legacy contracts are validated.

The first migration slice is Legal Affairs. The Razor Pages interface and API read live Oracle data in read-only mode. Create, edit, and delete operations remain disabled while business rules are validated. See [the discovery notes](docs/legal-legacy-discovery.md).

## Current framework target

Projects target .NET 10 LTS. Install the .NET 10 SDK before building or running them.

## Configuration

Oracle credentials are not committed. The API reads `Oracle:Host`, `Oracle:Port`, `Oracle:ServiceName`, `Oracle:UserName`, and `Oracle:Password` from local user-secrets or environment variables. Configure them for `ERP.Backend/src/ERP.Api/ERP.Api.csproj`; keep credentials out of source files.
