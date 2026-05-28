namespace BestGuest.Models;

public class SubmitOrderRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerTelegramUsername { get; set; }
    public string ItemsText { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public List<OrderItemQuantity> Items { get; set; } = new();
}

public class OrderItemQuantity
{
    public int Id { get; set; }
    public int Quantity { get; set; }
}
