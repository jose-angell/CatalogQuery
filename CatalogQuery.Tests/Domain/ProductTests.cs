using System.Globalization;
using CatalogQuery.Domain;

namespace CatalogQuery.Tests.Domain;

public class ProductTests
{
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly Guid _brandId = Guid.CreateVersion7();

    private Category NewCategory(string name = "Calzado") => new(name, _time);

    private Product NewProduct(
        string sku = "ABC-01",
        string name = "iPhone 15",
        Guid? brandId = null,
        decimal price = 10m,
        int stock = 1,
        IEnumerable<Category>? categories = null) =>
        new(sku, name, brandId ?? _brandId, price, stock, categories ?? [NewCategory()], _time);

    private static decimal ParseDecimal(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    [Fact]
    public void NewProduct_HasVersion7Id_IsActiveAndNotUpdated()
    {
        var product = NewProduct();

        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal(7, product.Id.Version);
        Assert.True(product.IsActive);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void NewProduct_TakesCreatedAtFromTimeProviderInUtc()
    {
        var product = NewProduct();

        Assert.Equal(_time.Now.UtcDateTime, product.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, product.CreatedAt.Kind);
    }

    [Fact]
    public void NewProduct_KeepsBrandPriceAndStock()
    {
        var product = NewProduct(price: 25.5m, stock: 3);

        Assert.Equal(_brandId, product.BrandId);
        Assert.Equal(25.5m, product.Price);
        Assert.Equal(3, product.Stock);
    }

    [Fact]
    public void NewProduct_NormalizesSku()
    {
        var product = NewProduct(sku: " abc-01 ");

        Assert.Equal("ABC-01", product.SKU);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc 01")]
    [InlineData("abc\t01")]
    public void NewProduct_RejectsInvalidSku(string? sku)
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(sku: sku!));
    }

    [Fact]
    public void NewProduct_AcceptsSkuOf50CharactersAfterTrimming()
    {
        var product = NewProduct(sku: $"  {new string('A', 50)}  ");

        Assert.Equal(50, product.SKU.Length);
    }

    [Fact]
    public void NewProduct_RejectsSkuOf51Characters()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(sku: new string('A', 51)));
    }

    [Fact]
    public void NewProduct_NormalizesNameKeepingCase()
    {
        var product = NewProduct(name: "  iPhone   15 ");

        Assert.Equal("iPhone 15", product.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NewProduct_RejectsMissingName(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(name: name!));
    }

    [Fact]
    public void NewProduct_AcceptsNameOf500CharactersAfterNormalizing()
    {
        var product = NewProduct(name: $"  {new string('a', 500)}  ");

        Assert.Equal(500, product.Name.Length);
    }

    [Fact]
    public void NewProduct_RejectsNameOf501Characters()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(name: new string('a', 501)));
    }

    [Fact]
    public void NewProduct_RejectsEmptyBrandId()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(brandId: Guid.Empty));
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("10.500")]
    [InlineData("9999999999999999.99")]
    public void NewProduct_AcceptsValidPrice(string value)
    {
        var price = ParseDecimal(value);

        var product = NewProduct(price: price);

        Assert.Equal(price, product.Price);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10.505")]
    [InlineData("10000000000000000")]
    public void NewProduct_RejectsInvalidPrice(string value)
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(price: ParseDecimal(value)));
    }

    [Fact]
    public void NewProduct_RejectsNegativeStock()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(stock: -1));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void IsAvailable_DependsOnStock(int stock, bool expected)
    {
        var product = NewProduct(stock: stock);

        Assert.Equal(expected, product.IsAvailable);
    }

    [Fact]
    public void NewProduct_RejectsNullCategories()
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new Product("ABC-01", "iPhone 15", _brandId, 10m, 1, null!, _time));
    }

    [Fact]
    public void NewProduct_RejectsEmptyCategories()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(categories: []));
    }

    [Fact]
    public void NewProduct_RejectsNullCategory()
    {
        Assert.ThrowsAny<ArgumentException>(() => NewProduct(categories: [NewCategory(), null!]));
    }

    [Fact]
    public void NewProduct_KeepsRepeatedCategoryOnce()
    {
        var category = NewCategory();

        var product = NewProduct(categories: [category, category]);

        Assert.Same(category, Assert.Single(product.Categories));
    }

    [Fact]
    public void Categories_CanBeSeveralAndSharedBetweenProducts()
    {
        var shoes = NewCategory();
        var sport = NewCategory("Deporte");

        var first = NewProduct(sku: "A-1", categories: [shoes, sport]);
        var second = NewProduct(sku: "A-2", categories: [shoes]);

        Assert.Equal([shoes, sport], first.Categories);
        Assert.Equal([shoes], second.Categories);
    }

    [Fact]
    public void NewProduct_AcceptsInactiveCategory()
    {
        var category = NewCategory();
        category.Deactivate(_time);

        var product = NewProduct(categories: [category]);

        Assert.Same(category, Assert.Single(product.Categories));
    }

    [Fact]
    public void Categories_CannotBeModifiedFromOutside()
    {
        var source = new List<Category> { NewCategory() };
        var product = NewProduct(categories: source);

        source.Clear();
        var exposed = (ICollection<Category>)product.Categories;

        Assert.Throws<NotSupportedException>(() => exposed.Clear());
        Assert.Throws<NotSupportedException>(() => exposed.Add(NewCategory("Hogar")));
        Assert.Single(product.Categories);
    }

    [Fact]
    public void ChangeSku_NormalizesSkuAndSetsUpdatedAtInUtc()
    {
        var product = NewProduct();
        _time.Now = _time.Now.AddHours(1);

        product.ChangeSku(" xyz-02 ", _time);

        Assert.Equal("XYZ-02", product.SKU);
        AssertUpdatedNow(product);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc 01")]
    [InlineData("AAAAAAAAAABBBBBBBBBBCCCCCCCCCCDDDDDDDDDDEEEEEEEEEEF")]
    public void ChangeSku_WithInvalidSku_ThrowsAndKeepsState(string? sku)
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.ChangeSku(sku!, _time));

        Assert.Equal("ABC-01", product.SKU);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void Rename_NormalizesNameAndSetsUpdatedAtInUtc()
    {
        var product = NewProduct();
        _time.Now = _time.Now.AddHours(1);

        product.Rename("  Galaxy   S30 ", _time);

        Assert.Equal("Galaxy S30", product.Name);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void Rename_ChangingOnlyCase_IsARealChange()
    {
        var product = NewProduct();

        product.Rename("IPHONE 15", _time);

        Assert.Equal("IPHONE 15", product.Name);
        AssertUpdatedNow(product);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rename_WithMissingName_ThrowsAndKeepsState(string? name)
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.Rename(name!, _time));

        Assert.Equal("iPhone 15", product.Name);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void Rename_WithNameOf501Characters_ThrowsAndKeepsState()
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.Rename(new string('a', 501), _time));

        Assert.Equal("iPhone 15", product.Name);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void ChangeBrand_SetsBrandAndUpdatedAtInUtc()
    {
        var product = NewProduct();
        var brandId = Guid.CreateVersion7();
        _time.Now = _time.Now.AddHours(1);

        product.ChangeBrand(brandId, _time);

        Assert.Equal(brandId, product.BrandId);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void ChangeBrand_WithEmptyId_ThrowsAndKeepsState()
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.ChangeBrand(Guid.Empty, _time));

        Assert.Equal(_brandId, product.BrandId);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void SkuNameAndBrand_WithSameNormalizedValue_DoNotChangeUpdatedAt()
    {
        var product = NewProduct();

        product.ChangeSku(" abc-01 ", _time);
        product.Rename("  iPhone   15 ", _time);
        product.ChangeBrand(_brandId, _time);

        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void ChangingSkuNameAndBrand_DoesNotChangeIdOrCreatedAt()
    {
        var product = NewProduct();
        var (id, createdAt) = (product.Id, product.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        product.ChangeSku("XYZ-02", _time);
        product.Rename("Galaxy S30", _time);
        product.ChangeBrand(Guid.CreateVersion7(), _time);

        Assert.Equal(id, product.Id);
        Assert.Equal(createdAt, product.CreatedAt);
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("25.50")]
    [InlineData("9999999999999999.99")]
    public void ChangePrice_SetsPriceAndUpdatedAtInUtc(string value)
    {
        var product = NewProduct();
        var price = ParseDecimal(value);
        _time.Now = _time.Now.AddHours(1);

        product.ChangePrice(price, _time);

        Assert.Equal(price, product.Price);
        AssertUpdatedNow(product);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10.505")]
    [InlineData("10000000000000000")]
    public void ChangePrice_WithInvalidPrice_ThrowsAndKeepsState(string value)
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.ChangePrice(ParseDecimal(value), _time));

        Assert.Equal(10m, product.Price);
        Assert.Null(product.UpdatedAt);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(5, true)]
    public void SetStock_SetsStockAvailabilityAndUpdatedAtInUtc(int stock, bool isAvailable)
    {
        var product = NewProduct();
        _time.Now = _time.Now.AddHours(1);

        product.SetStock(stock, _time);

        Assert.Equal(stock, product.Stock);
        Assert.Equal(isAvailable, product.IsAvailable);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void SetStock_WithNegativeValue_ThrowsAndKeepsState()
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.SetStock(-1, _time));

        Assert.Equal(1, product.Stock);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void PriceAndStock_WithSameValue_DoNotChangeUpdatedAt()
    {
        var product = NewProduct();

        product.ChangePrice(10.00m, _time);
        product.SetStock(1, _time);

        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void ChangingPriceAndStock_DoesNotChangeIdOrCreatedAt()
    {
        var product = NewProduct();
        var (id, createdAt) = (product.Id, product.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        product.ChangePrice(20m, _time);
        product.SetStock(7, _time);

        Assert.Equal(id, product.Id);
        Assert.Equal(createdAt, product.CreatedAt);
    }

    [Fact]
    public void AddCategory_AddsCategoryAndSetsUpdatedAtInUtc()
    {
        var shoes = NewCategory();
        var sport = NewCategory("Deporte");
        var product = NewProduct(categories: [shoes]);
        _time.Now = _time.Now.AddHours(1);

        product.AddCategory(sport, _time);

        Assert.Equal([shoes, sport], product.Categories);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void AddCategory_AlreadyAssigned_DoesNotChangeAnything()
    {
        var shoes = NewCategory();
        var product = NewProduct(categories: [shoes]);

        product.AddCategory(shoes, _time);

        Assert.Equal([shoes], product.Categories);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void AddCategory_AcceptsInactiveCategory()
    {
        var product = NewProduct();
        var category = NewCategory("Deporte");
        category.Deactivate(_time);

        product.AddCategory(category, _time);

        Assert.Contains(category, product.Categories);
    }

    [Fact]
    public void RemoveCategory_RemovesCategoryAndSetsUpdatedAtInUtc()
    {
        var shoes = NewCategory();
        var sport = NewCategory("Deporte");
        var product = NewProduct(categories: [shoes, sport]);
        _time.Now = _time.Now.AddHours(1);

        product.RemoveCategory(shoes, _time);

        Assert.Equal([sport], product.Categories);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void RemoveCategory_NotAssigned_DoesNotChangeAnything()
    {
        var shoes = NewCategory();
        var product = NewProduct(categories: [shoes]);

        product.RemoveCategory(NewCategory("Deporte"), _time);

        Assert.Equal([shoes], product.Categories);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void RemoveCategory_LastOne_ThrowsAndKeepsState()
    {
        var shoes = NewCategory();
        var product = NewProduct(categories: [shoes]);

        Assert.Throws<InvalidOperationException>(() => product.RemoveCategory(shoes, _time));

        Assert.Equal([shoes], product.Categories);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void AddAndRemoveCategory_WithNull_ThrowAndKeepState()
    {
        var product = NewProduct();

        Assert.ThrowsAny<ArgumentException>(() => product.AddCategory(null!, _time));
        Assert.ThrowsAny<ArgumentException>(() => product.RemoveCategory(null!, _time));

        Assert.Single(product.Categories);
        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void AddAndRemoveCategory_DoNotChangeIdOrCreatedAt()
    {
        var product = NewProduct();
        var (id, createdAt) = (product.Id, product.CreatedAt);
        var sport = NewCategory("Deporte");
        _time.Now = _time.Now.AddHours(1);

        product.AddCategory(sport, _time);
        product.RemoveCategory(sport, _time);

        Assert.Equal(id, product.Id);
        Assert.Equal(createdAt, product.CreatedAt);
    }

    [Fact]
    public void Deactivate_ActiveProduct_SetsInactiveAndUpdatedAtInUtc()
    {
        var product = NewProduct();
        _time.Now = _time.Now.AddHours(1);

        product.Deactivate(_time);

        Assert.False(product.IsActive);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void Activate_InactiveProduct_SetsActiveAndUpdatedAtInUtc()
    {
        var product = NewProduct();
        product.Deactivate(_time);
        _time.Now = _time.Now.AddHours(1);

        product.Activate(_time);

        Assert.True(product.IsActive);
        AssertUpdatedNow(product);
    }

    [Fact]
    public void Activate_ActiveProduct_DoesNotChangeUpdatedAt()
    {
        var product = NewProduct();

        product.Activate(_time);

        Assert.Null(product.UpdatedAt);
    }

    [Fact]
    public void Deactivate_InactiveProduct_DoesNotChangeUpdatedAt()
    {
        var product = NewProduct();
        product.Deactivate(_time);
        var updatedAt = product.UpdatedAt;
        _time.Now = _time.Now.AddHours(1);

        product.Deactivate(_time);

        Assert.Equal(updatedAt, product.UpdatedAt);
    }

    [Fact]
    public void DeactivateAndActivate_DoNotChangeIdOrCreatedAt()
    {
        var product = NewProduct();
        var (id, createdAt) = (product.Id, product.CreatedAt);
        _time.Now = _time.Now.AddHours(1);

        product.Deactivate(_time);
        product.Activate(_time);

        Assert.Equal(id, product.Id);
        Assert.Equal(createdAt, product.CreatedAt);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void IsAvailable_OnInactiveProduct_StillDependsOnStock(int stock, bool expected)
    {
        var product = NewProduct(stock: stock);

        product.Deactivate(_time);

        Assert.Equal(expected, product.IsAvailable);
    }

    private void AssertUpdatedNow(Product product)
    {
        Assert.Equal(_time.Now.UtcDateTime, product.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, product.UpdatedAt!.Value.Kind);
    }

    [Fact]
    public void Properties_HaveNoPublicSetter()
    {
        var publicSetters = typeof(Product).GetProperties()
            .Where(property => property.SetMethod?.IsPublic == true);

        Assert.Empty(publicSetters);
    }
}
