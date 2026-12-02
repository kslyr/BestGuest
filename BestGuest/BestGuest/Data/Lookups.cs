using BestGuest.Models;

namespace BestGuest.Data;

/// <summary>Довідник категорій товарів.</summary>
public class ProductCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
}

/// <summary>Довідник одиниць виміру (кг, л, шт, банка).</summary>
public class ProductUnit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
}

/// <summary>Довідник статусів замовлення.</summary>
public class OrderStatus
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}
