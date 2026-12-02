using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using BestGuest.Models;

namespace BestGuest.Data;

public class Order
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int StatusId { get; set; }
    public OrderStatus? StatusRef { get; set; }

    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<OrderItem> OrderItems { get; set; } = new();
    public List<OrderStatusHistory> History { get; set; } = new();

    // ---- Зручні обчислювані властивості (у БД не зберігаються) ----
    [NotMapped] public string CustomerName => Customer?.Name ?? string.Empty;
    [NotMapped] public string CustomerPhone => Customer?.Phone ?? string.Empty;
    [NotMapped] public string? CustomerTelegramUsername => Customer?.TelegramUsername;
    [NotMapped] public string Status => StatusRef?.Name ?? string.Empty;

    /// <summary>Текстовий список позицій (для адмінки та Telegram).</summary>
    [NotMapped]
    public string Items
    {
        get
        {
            var sb = new StringBuilder();
            foreach (var i in OrderItems)
            {
                var name = i.Product?.Name ?? "?";
                var unit = ProductUnits.ResolveUnit(i.Product?.Unit);
                sb.AppendLine($"• {name} — {i.Quantity:0.###} {unit} ({i.Quantity * i.UnitPrice:0.##} грн)");
            }
            return sb.ToString().TrimEnd();
        }
    }
}

/// <summary>Позиція замовлення (зв'язок N:M між замовленням і товаром).</summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public decimal Quantity { get; set; }

    /// <summary>Ціна за одиницю на момент замовлення.</summary>
    public decimal UnitPrice { get; set; }
}

/// <summary>Журнал змін статусу замовлення.</summary>
public class OrderStatusHistory
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int StatusId { get; set; }
    public OrderStatus? Status { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}
