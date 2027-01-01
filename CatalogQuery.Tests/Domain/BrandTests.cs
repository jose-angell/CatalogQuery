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
    public void Properties_HaveNoPublicSetter()
    {
        var publicSetters = typeof(Brand).GetProperties()
            .Where(property => property.SetMethod?.IsPublic == true);

        Assert.Empty(publicSetters);
    }
}
