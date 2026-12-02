using BestGuest.Models;

namespace BestGuest.Data;

/// <summary>Фермер (виробник), якому належать товари.</summary>
public class Farmer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Region { get; set; }
    public string? TelegramChatId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Product> Products { get; set; } = new();
}
