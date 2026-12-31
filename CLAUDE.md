# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

Run from the repository root.

```sh
dotnet build CatalogQuery.slnx
dotnet run --project CatalogQuery                          # "http" profile: http://localhost:5201
dotnet run --project CatalogQuery --launch-profile https   # also https://localhost:7014
dotnet watch --project CatalogQuery                        # hot reload
dotnet format CatalogQuery.slnx                            # add --verify-no-changes to only check
```

The project targets `net10.0`, and the `.slnx` solution format needs .NET SDK 9.0.200 or later.

There is no test project yet. Once one is added to the solution, run a single test with `dotnet test --filter "FullyQualifiedName~TestName"`.

`CatalogQuery/CatalogQuery.http` holds sample requests against the `http` profile.

## Architecture

A single ASP.NET Core Web API project using attribute-routed controllers (not minimal APIs), with nullable reference types and implicit usings enabled.

The code is still the unmodified `webapi` template: `WeatherForecastController` and `WeatherForecast` are placeholders, and nothing related to catalog querying exists yet. There is no data access, service layer or OpenAPI/Swagger setup, so there are no established conventions for these to follow.

`Program.cs` calls `UseAuthorization()`, but no authentication or authorization services or policies are configured.
