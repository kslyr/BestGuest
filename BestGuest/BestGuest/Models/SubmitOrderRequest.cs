namespace BestGuest.Models;

/// <summary>Запит на оформлення замовлення. Ціни та суму клієнт НЕ передає — сервер рахує сам.</summary>
public class SubmitOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerTelegramUsername { get; set; }
    public List<OrderItemQuantity> Items { get; set; } = new();
}

public class OrderItemQuantity
{
    public int Id { get; set; }
    public decimal Quantity { get; set; }
}
