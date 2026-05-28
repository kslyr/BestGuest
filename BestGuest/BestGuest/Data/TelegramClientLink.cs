namespace BestGuest.Data;

/// <summary>Зв'язок @username клієнта з chat_id після /start у боті.</summary>
public class TelegramClientLink
{
    public int Id { get; set; }

    /// <summary>Username без символу @, нижній регістр.</summary>
    public string Username { get; set; } = string.Empty;

    public long ChatId { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
