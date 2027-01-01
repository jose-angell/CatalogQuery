using CatalogQuery.Domain;

namespace CatalogQuery.Tests.Domain;

public class CategoryTests
{
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void NewCategory_HasVersion7Id_IsActiveAndNotUpdated()
    {
        var category = new Category("Calzado", _time);

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal(7, category.Id.Version);
        Assert.True(category.IsActive);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void NewCategory_TakesCreatedAtFromTimeProviderInUtc()
    {
        var category = new Category("Calzado", _time);

        Assert.Equal(_time.Now.UtcDateTime, category.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, category.CreatedAt.Kind);
    }

    [Theory]
    [InlineData("  Ropa   deportiva ", "ROPA DEPORTIVA")]
    [InlineData("Ropa\t\ndeportiva", "ROPA DEPORTIVA")]
    [InlineData("Electrónica", "ELECTRÓNICA")]
    public void NewCategory_NormalizesName(string name, string expected)
    {
        var category = new Category(name, _time);

        Assert.Equal(expected, category.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NewCategory_RejectsMissingName(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Category(name!, _time));
    }

    [Fact]
    public void NewCategory_AcceptsNameOf200CharactersAfterNormalizing()
    {
        var name = $"  {new string('A', 200)}  ";

        var category = new Category(name, _time);

        Assert.Equal(200, category.Name.Length);
    }

    [Fact]
    public void NewCategory_RejectsNameOf201Characters()
    {
        var name = new string('A', 201);

        Assert.ThrowsAny<ArgumentException>(() => new Category(name, _time));
    }

    [Fact]
    public void Rename_NormalizesNameAndSetsUpdatedAtInUtc()
    {
        var category = new Category("Calzado", _time);
        _time.Now = _time.Now.AddHours(1);

        category.Rename("  Ropa   deportiva ", _time);

        Assert.Equal("ROPA DEPORTIVA", category.Name);
        Assert.Equal(_time.Now.UtcDateTime, category.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, category.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Rename_DoesNotChangeIdOrCreatedAt()
    {
        var category = new Category("Calzado", _time);
        var (id, createdAt) = (category.Id, category.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        category.Rename("Hogar", _time);

        Assert.Equal(id, category.Id);
        Assert.Equal(createdAt, category.CreatedAt);
    }

    [Fact]
    public void Rename_ToSameNormalizedName_DoesNotChangeUpdatedAt()
    {
        var category = new Category("Ropa", _time);
        _time.Now = _time.Now.AddHours(1);
        category.Rename("Calzado", _time);
        var updatedAt = category.UpdatedAt;
        _time.Now = _time.Now.AddHours(1);

        category.Rename("  calzado ", _time);

        Assert.Equal(updatedAt, category.UpdatedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_WithMissingName_ThrowsAndKeepsState(string? name)
    {
        var category = new Category("Calzado", _time);

        Assert.ThrowsAny<ArgumentException>(() => category.Rename(name!, _time));

        Assert.Equal("CALZADO", category.Name);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Rename_WithNameOf201Characters_ThrowsAndKeepsState()
    {
        var category = new Category("Calzado", _time);

        Assert.ThrowsAny<ArgumentException>(() => category.Rename(new string('A', 201), _time));

        Assert.Equal("CALZADO", category.Name);
        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Deactivate_ActiveCategory_SetsInactiveAndUpdatedAtInUtc()
    {
        var category = new Category("Calzado", _time);
        _time.Now = _time.Now.AddHours(1);

        category.Deactivate(_time);

        Assert.False(category.IsActive);
        Assert.Equal(_time.Now.UtcDateTime, category.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, category.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Activate_InactiveCategory_SetsActiveAndUpdatedAtInUtc()
    {
        var category = new Category("Calzado", _time);
        category.Deactivate(_time);
        _time.Now = _time.Now.AddHours(1);

        category.Activate(_time);

        Assert.True(category.IsActive);
        Assert.Equal(_time.Now.UtcDateTime, category.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, category.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Activate_ActiveCategory_DoesNotChangeUpdatedAt()
    {
        var category = new Category("Calzado", _time);

        category.Activate(_time);

        Assert.Null(category.UpdatedAt);
    }

    [Fact]
    public void Deactivate_InactiveCategory_DoesNotChangeUpdatedAt()
    {
        var category = new Category("Calzado", _time);
        category.Deactivate(_time);
        var updatedAt = category.UpdatedAt;
        _time.Now = _time.Now.AddHours(1);

        category.Deactivate(_time);

        Assert.Equal(updatedAt, category.UpdatedAt);
    }

    [Fact]
    public void DeactivateAndActivate_DoNotChangeIdOrCreatedAt()
    {
        var category = new Category("Calzado", _time);
        var (id, createdAt) = (category.Id, category.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        category.Deactivate(_time);
        category.Activate(_time);

        Assert.Equal(id, category.Id);
        Assert.Equal(createdAt, category.CreatedAt);
    }

    [Fact]
    public void Properties_HaveNoPublicSetter()
    {
        var publicSetters = typeof(Category).GetProperties()
            .Where(property => property.SetMethod?.IsPublic == true);

        Assert.Empty(publicSetters);
    }
}
