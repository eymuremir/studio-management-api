using System.ComponentModel.DataAnnotations;

namespace StudioManagement.Services;

// Salon, eğitmen ve ders türü adları için ortak doğrulama kuralı.
public static class CatalogRules
{
    public static string Name(string? name, string field)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length < 2 || trimmed.Length > 100)
            throw new ValidationException($"{field} boş olamaz; 2-100 karakter olmalıdır.");
        return trimmed;
    }
}
