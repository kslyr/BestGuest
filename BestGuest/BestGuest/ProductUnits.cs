namespace BestGuest;

/// <summary>
/// Одиниці виміру для товарів (кг, л, шт тощо).
/// </summary>
public static class ProductUnits
{
    public const string Kg = "\u043a\u0433";
    public const string Liter = "\u043b";
    public const string Piece = "\u0448\u0442";
    public const string Jar = "\u0431\u0430\u043d\u043a\u0430";

    public static readonly string[] All = { Kg, Liter, Piece, Jar };

    /// <summary>
    /// Підбирає одиницю за категорією та назвою (молоко → л, яйця → шт, овочі → кг).
    /// </summary>
    public static string Resolve(string? category, string name)
    {
        var n = name.ToLowerInvariant();
        var cat = category?.Trim() ?? "";

        if (cat == ProductCategories.Dairy || ProductCategories.Resolve(cat, name) == ProductCategories.Dairy)
        {
            if (ContainsAny(n, "молок", "кефір", "кефир", "йогурт", "ряжанк", "айран"))
                return Liter;
            if (ContainsAny(n, "яйц"))
                return Piece;
            return Kg;
        }

        if (cat == ProductCategories.Honey)
            return ContainsAny(n, "банк", "скло") ? Jar : Kg;

        if (cat == ProductCategories.Vegetables || cat == ProductCategories.Fruits)
            return Kg;

        if (ContainsAny(n, "молок", "кефір", "кефир", "йогурт"))
            return Liter;
        if (ContainsAny(n, "яйц"))
            return Piece;
        if (ContainsAny(n, "мед") && ContainsAny(n, "банк", "скло"))
            return Jar;

        return Kg;
    }

    public static string FormatPrice(decimal price, string? unit)
        => $"{price:F2} грн/{ResolveUnit(unit)}";

    public static string ResolveUnit(string? unit)
        => string.IsNullOrWhiteSpace(unit) ? Kg : unit.Trim();

    private static bool ContainsAny(string text, params string[] parts)
    {
        foreach (var part in parts)
        {
            if (text.Contains(part, StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
