namespace BestGuest.Services;

public class TelegramOptions
{
    public const string SectionName = "Telegram";

    public TelegramBotSettings Farmer { get; set; } = new();
    public TelegramBotSettings Client { get; set; } = new();
}

public class TelegramBotSettings
{
    public string BotToken { get; set; } = string.Empty;
    public string ChatId { get; set; } = string.Empty;
    public string BotLink { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}
