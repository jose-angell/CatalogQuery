using CatalogQuery.Domain;

namespace CatalogQuery.Tests.Domain;

public class BrandTests
{
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void NewBrand_HasVersion7Id_IsActiveAndNotUpdated()
    {
        var brand = new Brand("Acme", _time);

        Assert.NotEqual(Guid.Empty, brand.Id);
        Assert.Equal(7, brand.Id.Version);
        Assert.True(brand.IsActive);
        Assert.Null(brand.UpdatedAt);
    }

    [Fact]
    public void NewBrand_TakesCreatedAtFromTimeProviderInUtc()
    {
        var brand = new Brand("Acme", _time);

        Assert.Equal(_time.Now.UtcDateTime, brand.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, brand.CreatedAt.Kind);
    }

    [Theory]
    [InlineData("  Coca   Cola ", "COCA COLA")]
    [InlineData("Coca\t\nCola", "COCA COLA")]
    [InlineData("Nestlé", "NESTLÉ")]
    public void NewBrand_NormalizesName(string name, string expected)
    {
        var brand = new Brand(name, _time);

        Assert.Equal(expected, brand.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NewBrand_RejectsMissingName(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Brand(name!, _time));
    }

    [Fact]
    public void NewBrand_AcceptsNameOf200CharactersAfterNormalizing()
    {
        var name = $"  {new string('A', 200)}  ";

        var brand = new Brand(name, _time);

        Assert.Equal(200, brand.Name.Length);
    }

    [Fact]
    public void NewBrand_RejectsNameOf201Characters()
    {
        var name = new string('A', 201);

        Assert.ThrowsAny<ArgumentException>(() => new Brand(name, _time));
    }

    [Fact]
    public void Rename_NormalizesNameAndSetsUpdatedAtInUtc()
    {
        var brand = new Brand("Acme", _time);
        _time.Now = _time.Now.AddHours(1);

        brand.Rename("  Coca   Cola ", _time);

        Assert.Equal("COCA COLA", brand.Name);
        Assert.Equal(_time.Now.UtcDateTime, brand.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, brand.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Rename_DoesNotChangeIdOrCreatedAt()
    {
        var brand = new Brand("Acme", _time);
        var (id, createdAt) = (brand.Id, brand.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        brand.Rename("Globex", _time);

        Assert.Equal(id, brand.Id);
        Assert.Equal(createdAt, brand.CreatedAt);
    }

    [Fact]
    public void Rename_ToSameNormalizedName_DoesNotChangeUpdatedAt()
    {
        var brand = new Brand("Coca Cola", _time);
        _time.Now = _time.Now.AddHours(1);
        brand.Rename("Acme", _time);
        var updatedAt = brand.UpdatedAt;
        _time.Now = _time.Now.AddHours(1);

        brand.Rename("  acme ", _time);

        Assert.Equal(updatedAt, brand.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_WithMissingName_ThrowsAndKeepsState(string? name)
    {
        var brand = new Brand("Acme", _time);

        Assert.ThrowsAny<ArgumentException>(() => brand.Rename(name!, _time));

        Assert.Equal("ACME", brand.Name);
        Assert.Null(brand.UpdatedAt);
    }

    [Fact]
    public void Rename_WithNameOf201Characters_ThrowsAndKeepsState()
    {
        var brand = new Brand("Acme", _time);

        Assert.ThrowsAny<ArgumentException>(() => brand.Rename(new string('A', 201), _time));

        Assert.Equal("ACME", brand.Name);
        Assert.Null(brand.UpdatedAt);
    }

    [Fact]
    public void Deactivate_ActiveBrand_SetsInactiveAndUpdatedAtInUtc()
    {
        var brand = new Brand("Acme", _time);
        _time.Now = _time.Now.AddHours(1);

        brand.Deactivate(_time);

        Assert.False(brand.IsActive);
        Assert.Equal(_time.Now.UtcDateTime, brand.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, brand.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Activate_InactiveBrand_SetsActiveAndUpdatedAtInUtc()
    {
        var brand = new Brand("Acme", _time);
        brand.Deactivate(_time);
        _time.Now = _time.Now.AddHours(1);

        brand.Activate(_time);

        Assert.True(brand.IsActive);
        Assert.Equal(_time.Now.UtcDateTime, brand.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, brand.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Activate_ActiveBrand_DoesNotChangeUpdatedAt()
    {
        var brand = new Brand("Acme", _time);

        brand.Activate(_time);

        Assert.Null(brand.UpdatedAt);
    }

    [Fact]
    public void Deactivate_InactiveBrand_DoesNotChangeUpdatedAt()
    {
        var brand = new Brand("Acme", _time);
        brand.Deactivate(_time);
        var updatedAt = brand.UpdatedAt;
        _time.Now = _time.Now.AddHours(1);

        brand.Deactivate(_time);

        Assert.Equal(updatedAt, brand.UpdatedAt);
    }

    [Fact]
    public void DeactivateAndActivate_DoNotChangeIdOrCreatedAt()
    {
        var brand = new Brand("Acme", _time);
        var (id, createdAt) = (brand.Id, brand.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        brand.Deactivate(_time);
        brand.Activate(_time);

        Assert.Equal(id, brand.Id);
        Assert.Equal(createdAt, brand.CreatedAt);
    }

    [Fact]
    public void Properties_HaveNoPublicSetter()
    {
        var publicSetters = typeof(Brand).GetProperties()
            .Where(property => property.SetMethod?.IsPublic == true);

        Assert.Empty(publicSetters);
    }
}
