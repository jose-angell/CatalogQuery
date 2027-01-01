namespace CatalogQuery.Domain;

public class Category
{
    private const int NameMaxLength = 200;

    // Para Entity Framework Core: al leer de la base asigna las propiedades sin validar.
    private Category()
    {
        Name = null!;
    }

    public Category(string name, TimeProvider timeProvider)
    {
        Name = NormalizeName(name);
        Id = Guid.CreateVersion7();
        IsActive = true;
        CreatedAt = timeProvider.GetUtcNow().UtcDateTime;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public void Rename(string name, TimeProvider timeProvider)
    {
        var normalized = NormalizeName(name);

        if (normalized == Name)
        {
            return;
        }

        Name = normalized;
        UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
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
        UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
    }

    private static string NormalizeName(string name) =>
        NameNormalizer.Normalize(name, NameMaxLength, toUpperCase: true);
}
