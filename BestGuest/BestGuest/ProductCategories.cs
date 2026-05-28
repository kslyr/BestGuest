namespace BestGuest;

/// <summary>
/// Категорії фільтра на головній. Значення мають збігатися з option value у Products.cshtml.
/// </summary>
public static class ProductCategories
{
    // Unicode-escape, щоб файл не ламався через кодування Windows-1251
    public const string All = "\u0423\u0441\u0456";       // Усі
    public const string Vegetables = "\u041e\u0432\u043e\u0447\u0456";  // Овочі
    public const string Fruits = "\u0424\u0440\u0443\u043a\u0442\u0438"; // Фрукти
    public const string Dairy = "\u041c\u043e\u043b\u043e\u0447\u043d\u0456"; // Молочні
    public const string Honey = "\u041c\u0435\u0434";       // Мед

    /// <summary>
    /// Якщо в БД Category порожня — визначаємо за назвою товару (молоко, сир, яйця → Молочні).
    /// </summary>
    public static string Resolve(string? category, string name)
    {
        if (!string.IsNullOrWhiteSpace(category))
            return category.Trim();

        var n = name.ToLowerInvariant();

        if (ContainsAny(n, "молок", "сир", "яйц", "кефір", "кефир", "йогурт", "масло", "сметан", "творог", "пармезан", "моцарел"))
            return Dairy;

        if (ContainsAny(n, "мед", "прополіс", "бджол"))
            return Honey;

        if (ContainsAny(n, "яблук", "груш", "банан", "виноград", "полуниц", "черешн", "персик", "абрикос", "фрукт", "апельсин", "мандарин"))
            return Fruits;

        if (ContainsAny(n, "помідор", "огірок", "картопл", "цибул", "моркв", "капуст", "перець", "зелень", "салат", "овоч", "буряк", "часник"))
            return Vegetables;

        return All;
    }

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
