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

Domain entities live in `CatalogQuery/Domain` (namespace `CatalogQuery.Domain`); they are `Brand`, `Category` and `Product`. `WeatherForecastController` and `WeatherForecast` are still `webapi` template placeholders. There is no data access, service layer or OpenAPI/Swagger setup, so there are no established conventions for these to follow.

Entity conventions:

- Properties have private setters, and state changes go through methods such as `Rename` or `Deactivate`.
- A private parameterless constructor is reserved for Entity Framework Core.
- `Id` is a `Guid.CreateVersion7()` assigned in the constructor.
- Dates are UTC and come from a `TimeProvider` parameter. `UpdatedAt` stays `null` until a value really changes; a rejected operation changes nothing.
- Invalid values throw `ArgumentException` or a derived type.
- Names are normalized through `NameNormalizer`: trimmed and inner whitespace collapsed. `Brand.Name` and `Category.Name` are also upper-cased (max 200 characters). `Product.Name` keeps its casing (max 500).
- `Product.SKU` is trimmed, upper-cased, has no whitespace and is at most 50 characters.
- `Product.Price` is greater than 0, at most `9999999999999999.99` and has at most 2 decimals; it is never rounded. `Stock` is zero or more, and `IsAvailable` is computed as `Stock > 0`.
- `Product` and `Category` are many-to-many. `Product.Categories` is read-only and changes through `AddCategory` and `RemoveCategory`; a product always keeps at least one category (removing the last one throws `InvalidOperationException`). Categories must be loaded before modifying them.
- `Product` references its brand only by `BrandId`. There are no `Product.Brand` or `Category.Products` navigation properties. Inactive brands and categories can still be assigned.
- Uniqueness of `Brand.Name`, `Category.Name` and `Product.SKU` is not enforced yet; it needs unique indexes once persistence exists.

Public catalog visibility (future queries must apply it; administrators see everything):

- A product is visible only if it is active, its brand is active and it has at least one active category.
- Inactive categories are hidden, also inside products that remain visible.
- Deactivating a brand or a category never modifies its products.

`Program.cs` calls `UseAuthorization()`, but no authentication or authorization services or policies are configured.
