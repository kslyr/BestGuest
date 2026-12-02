using BestGuest.Models;
using Microsoft.EntityFrameworkCore;

namespace BestGuest.Data;

/// <summary>Демонстраційні дані для першого запуску (якщо таблиця товарів порожня).</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Products.AnyAsync())
            return;

        var cats = await db.ProductCategories.ToDictionaryAsync(c => c.Name);
        var units = await db.ProductUnits.ToDictionaryAsync(u => u.Name);

        Farmer F(string name, string region) => new() { Name = name, Region = region };
        var david = F("Давид", "Київська обл.");
        var oleksiy = F("Олексій", "Київська обл.");
        var anna = F("Анна", "Київська обл.");
        var oleksandr = F("Олександр", "Київська обл.");
        var yaroslav = F("Ярослав", "Київська обл.");
        var dmytro = F("Дмитро", "Київська обл.");
        db.Farmers.AddRange(david, oleksiy, anna, oleksandr, yaroslav, dmytro);

        Product P(string name, decimal price, decimal qty, string desc, Farmer farmer, string cat, string unit) => new()
        {
            Name = name, Price = price, Quantity = qty, Description = desc,
            Farmer = farmer, CategoryRef = cats[cat], UnitRef = units[unit]
        };

        db.Products.AddRange(
            P("Сир Пармезан", 350, 10, "Витриманий сир з коров'ячого молока.", david, ProductCategories.Dairy, ProductUnits.Kg),
            P("Яйця", 8.5m, 120, "Домашні яйця від вільних курей.", oleksiy, ProductCategories.Dairy, ProductUnits.Piece),
            P("Молоко", 45, 30, "Пастеризоване, ранковий надій.", anna, ProductCategories.Dairy, ProductUnits.Liter),
            P("Томати", 75, 25, "Свіжі томати з теплиці.", oleksandr, ProductCategories.Vegetables, ProductUnits.Kg),
            P("Мед липовий", 300, 15, "Натуральний липовий мед з власної пасіки.", yaroslav, ProductCategories.Honey, ProductUnits.Jar),
            P("Яблука", 55, 40, "Яблука сорту Білий налив.", dmytro, ProductCategories.Fruits, ProductUnits.Kg));

        await db.SaveChangesAsync();
    }
}
