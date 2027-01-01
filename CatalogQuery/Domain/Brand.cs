namespace CatalogQuery.Domain;

public class Brand
{
    private const int NameMaxLength = 200;

    // Para Entity Framework Core: al leer de la base asigna las propiedades sin validar.
    private Brand()
    {
        Name = null!;
    }

    public Brand(string name, TimeProvider timeProvider)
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

    private static string NormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // Sin separadores explícitos, Split corta por cualquier espacio en blanco.
        var words = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var normalized = string.Join(' ', words).ToUpperInvariant();

        if (normalized.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"El nombre no puede superar los {NameMaxLength} caracteres.",
                nameof(name));
        }

        return normalized;
    }
}
