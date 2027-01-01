namespace CatalogQuery.Domain;

internal static class NameNormalizer
{
    // Recorta, colapsa los espacios internos y valida la longitud del resultado.
    public static string Normalize(string name, int maxLength, bool toUpperCase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // Sin separadores explícitos, Split corta por cualquier espacio en blanco.
        var words = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var normalized = string.Join(' ', words);

        if (toUpperCase)
        {
            normalized = normalized.ToUpperInvariant();
        }

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(
                $"El nombre no puede superar los {maxLength} caracteres.",
                nameof(name));
        }

        return normalized;
    }
}
