namespace AutoService.Models;
public static class CarCatalog
{
    public static readonly Dictionary<string, string[]> Models = new()
    {
        ["BMW"] = new[] { "3 Series", "5 Series", "X3", "X5" },
        ["Audi"] = new[] { "A3", "A4", "A6", "Q5" },
        ["Mercedes-Benz"] = new[] { "C-Class", "E-Class", "GLC" },
        ["Volkswagen"] = new[] { "Golf", "Passat", "Tiguan" },
        ["Toyota"] = new[] { "Corolla", "Camry", "RAV4" }
    };
    public static IEnumerable<string> For(string brand, int year)
    {
        if (!Models.TryGetValue(brand, out var models)) return Array.Empty<string>();
        // Демонстраційний каталог, а не точна база комплектацій за роками.
        return year < 2010 ? models.Take(2) : models;
    }
}
