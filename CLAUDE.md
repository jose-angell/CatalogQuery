# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

Run from the repository root.

```sh
dotnet build CatalogQuery.slnx
dotnet test CatalogQuery.slnx
dotnet run --project CatalogQuery                          # "http" profile: http://localhost:5201
dotnet run --project CatalogQuery --launch-profile https   # also https://localhost:7014
dotnet watch --project CatalogQuery                        # hot reload
dotnet format CatalogQuery.slnx                            # add --verify-no-changes to only check
```

The project targets `net10.0`, and the `.slnx` solution format needs .NET SDK 9.0.200 or later.

Tests live in `CatalogQuery.Tests` (xUnit). Run a single test with `dotnet test CatalogQuery.slnx --filter "FullyQualifiedName~TestName"`.

`CatalogQuery/CatalogQuery.http` holds sample requests against the `http` profile.

## Architecture

A single ASP.NET Core Web API project using attribute-routed controllers (not minimal APIs), with nullable reference types and implicit usings enabled.

Domain entities live in `CatalogQuery/Domain` (namespace `CatalogQuery.Domain`); `Brand` is the only one so far. `WeatherForecastController` and `WeatherForecast` are still `webapi` template placeholders. There is no data access, service layer or OpenAPI/Swagger setup, so there are no established conventions for these to follow.

Entity conventions, as set by `Brand`:

- Properties have private setters, and state changes go through methods such as `Rename` or `Deactivate`.
- A private parameterless constructor is reserved for Entity Framework Core.
- `Id` is a `Guid.CreateVersion7()` assigned in the constructor.
- Dates are UTC and come from a `TimeProvider` parameter. `UpdatedAt` stays `null` until a value really changes.
- `Brand.Name` is trimmed, inner whitespace is collapsed and it is upper-cased (max 200 characters). Invalid names throw `ArgumentException`. Uniqueness is not enforced yet; it needs a unique index once persistence exists.
- Deactivating a brand must hide it and all its products from the public catalog, while administrators still see them. Future catalog queries must filter by the brand's `IsActive` instead of changing the products.

`Program.cs` calls `UseAuthorization()`, but no authentication or authorization services or policies are configured.
