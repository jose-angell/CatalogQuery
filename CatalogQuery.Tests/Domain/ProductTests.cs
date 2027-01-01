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
    public void Properties_HaveNoPublicSetter()
    {
        var publicSetters = typeof(Product).GetProperties()
            .Where(property => property.SetMethod?.IsPublic == true);

        Assert.Empty(publicSetters);
    }
}
