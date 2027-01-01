namespace CatalogQuery.Domain;

public class Product
{
    private const int SkuMaxLength = 50;
    private const int NameMaxLength = 500;
    private const int PriceDecimals = 2;

    // Límite de numeric(18,2).
    private const decimal PriceMaxValue = 9999999999999999.99m;

    private readonly List<Category> _categories = [];

    // Para Entity Framework Core: al leer de la base asigna las propiedades sin validar.
    private Product()
    {
        SKU = null!;
        Name = null!;
    }

    public Product(
        string sku,
        string name,
        Guid brandId,
        decimal price,
        int stock,
        IEnumerable<Category> categories,
        TimeProvider timeProvider)
    {
        SKU = NormalizeSku(sku);
        Name = NormalizeName(name);
        BrandId = ValidateBrandId(brandId);
        Price = ValidatePrice(price);
        Stock = ValidateStock(stock);
        _categories = ValidateCategories(categories);
        Id = Guid.CreateVersion7();
        IsActive = true;
        CreatedAt = timeProvider.GetUtcNow().UtcDateTime;
    }

    public Guid Id { get; private set; }

    public string SKU { get; private set; }

    public string Name { get; private set; }

    public Guid BrandId { get; private set; }

    public decimal Price { get; private set; }

    public int Stock { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<Category> Categories => _categories.AsReadOnly();

    public bool IsAvailable => Stock > 0;

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public void ChangeSku(string sku, TimeProvider timeProvider)
    {
        var normalized = NormalizeSku(sku);

        if (normalized == SKU)
        {
            return;
        }

        SKU = normalized;
        Touch(timeProvider);
    }

    public void Rename(string name, TimeProvider timeProvider)
    {
        var normalized = NormalizeName(name);

        if (normalized == Name)
        {
            return;
        }

        Name = normalized;
        Touch(timeProvider);
    }

    public void ChangeBrand(Guid brandId, TimeProvider timeProvider)
    {
        var validated = ValidateBrandId(brandId);

        if (validated == BrandId)
        {
            return;
        }

        BrandId = validated;
        Touch(timeProvider);
    }

    public void ChangePrice(decimal price, TimeProvider timeProvider)
    {
        var validated = ValidatePrice(price);

        if (validated == Price)
        {
            return;
        }

        Price = validated;
        Touch(timeProvider);
    }

    public void SetStock(int stock, TimeProvider timeProvider)
    {
        var validated = ValidateStock(stock);

        if (validated == Stock)
        {
            return;
        }

        Stock = validated;
        Touch(timeProvider);
    }

    public void AddCategory(Category category, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (_categories.Any(assigned => assigned.Id == category.Id))
        {
            return;
        }

        _categories.Add(category);
        Touch(timeProvider);
    }

    public void RemoveCategory(Category category, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(category);

        var index = _categories.FindIndex(assigned => assigned.Id == category.Id);

        if (index < 0)
        {
            return;
        }

        if (_categories.Count == 1)
        {
            throw new InvalidOperationException("El producto debe tener al menos una categoría.");
        }

        _categories.RemoveAt(index);
        Touch(timeProvider);
    }

    public void Activate(TimeProvider timeProvider) => SetActive(true, timeProvider);

    public void Deactivate(TimeProvider timeProvider) => SetActive(false, timeProvider);

    private void SetActive(bool isActive, TimeProvider timeProvider)
    {
        if (IsActive == isActive)
        {
            return;
        }

        IsActive = isActive;
        Touch(timeProvider);
    }

    private void Touch(TimeProvider timeProvider) =>
        UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

    private static string NormalizeSku(string sku)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);

        var normalized = sku.Trim().ToUpperInvariant();

        if (normalized.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException("El SKU no puede contener espacios.", nameof(sku));
        }

        if (normalized.Length > SkuMaxLength)
        {
            throw new ArgumentException(
                $"El SKU no puede superar los {SkuMaxLength} caracteres.",
                nameof(sku));
        }

        return normalized;
    }

    private static string NormalizeName(string name) =>
        NameNormalizer.Normalize(name, NameMaxLength, toUpperCase: false);

    private static Guid ValidateBrandId(Guid brandId)
    {
        if (brandId == Guid.Empty)
        {
            throw new ArgumentException("La marca es obligatoria.", nameof(brandId));
        }

        return brandId;
    }

    private static decimal ValidatePrice(decimal price)
    {
        if (price <= 0 || price > PriceMaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                price,
                $"El precio debe ser mayor que 0 y no superar {PriceMaxValue}.");
        }

        // Compara por valor: 10.500 es válido y 10.505 no.
        if (decimal.Round(price, PriceDecimals) != price)
        {
            throw new ArgumentException(
                $"El precio no puede tener más de {PriceDecimals} decimales.",
                nameof(price));
        }

        return price;
    }

    private static int ValidateStock(int stock)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stock);

        return stock;
    }

    private static List<Category> ValidateCategories(IEnumerable<Category> categories)
    {
        ArgumentNullException.ThrowIfNull(categories);

        var list = categories.ToList();

        if (list.Count == 0)
        {
            throw new ArgumentException(
                "El producto debe tener al menos una categoría.",
                nameof(categories));
        }

        if (list.Any(category => category is null))
        {
            throw new ArgumentException(
                "La lista no puede contener categorías nulas.",
                nameof(categories));
        }

        return list.DistinctBy(category => category.Id).ToList();
    }
}
