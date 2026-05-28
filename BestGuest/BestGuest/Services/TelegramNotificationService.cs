using System.Text.Json;
using System.Text.Json.Serialization;
using BestGuest.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BestGuest.Services;

public class TelegramNotificationService
{
    private readonly TelegramOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TelegramNotificationService> _logger;

    public TelegramNotificationService(
        IOptions<TelegramOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<TelegramNotificationService> logger)
    {
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public Task NotifyFarmerAsync(string message, CancellationToken cancellationToken = default)
        => SendMessageAsync(_options.Farmer, _options.Farmer.ChatId, message, null, cancellationToken);

    public Task NotifyFarmerNewOrderAsync(int orderId, string message, CancellationToken cancellationToken = default)
    {
        var keyboard = new
        {
            inline_keyboard = new[]
            {
                new[]
                {
                    new { text = "\u23f3 \u0413\u043e\u0442\u0443\u0454\u0442\u044c\u0441\u044f", callback_data = $"ord:{orderId}:ready" },
                    new { text = "\ud83d\ude9a \u0412\u0456\u0434\u043f\u0440\u0430\u0432\u043b\u0435\u043d\u043e", callback_data = $"ord:{orderId}:sent" }
                },
                new[]
                {
                    new { text = "\u2705 \u0412\u0438\u043a\u043e\u043d\u0430\u043d\u043e", callback_data = $"ord:{orderId}:done" }
                }
            }
        };
        return SendMessageAsync(_options.Farmer, _options.Farmer.ChatId, message, keyboard, cancellationToken);
    }

    public async Task<bool> NotifyClientByUsernameAsync(
        AppDbContext db,
        string? username,
        string message,
        CancellationToken cancellationToken = default)
    {
        var normalized = TelegramUsernameHelper.Normalize(username);
        if (normalized == null)
            return false;

        if (!_options.Client.Enabled || string.IsNullOrWhiteSpace(_options.Client.BotToken))
        {
            _logger.LogWarning("Client Telegram bot is not configured.");
            return false;
        }

        var link = await db.TelegramClientLinks
            .FirstOrDefaultAsync(l => l.Username == normalized, cancellationToken);

        if (link == null)
        {
            _logger.LogWarning("Telegram user @{Username} not found. Ask client to /start the bot first.", normalized);
            return false;
        }

        await SendMessageAsync(_options.Client, link.ChatId.ToString(), message, null, cancellationToken);
        return true;
    }

    public async Task HandleClientMessageAsync(AppDbContext db, JsonElement update, CancellationToken cancellationToken = default)
    {
        if (!_options.Client.Enabled || string.IsNullOrWhiteSpace(_options.Client.BotToken))
            return;

        if (!update.TryGetProperty("message", out var message))
            return;

        if (!message.TryGetProperty("chat", out var chat) || !chat.TryGetProperty("id", out var chatIdProp))
            return;

        var chatId = chatIdProp.GetInt64();
        var text = message.TryGetProperty("text", out var textProp) ? textProp.GetString() ?? "" : "";

        if (!text.StartsWith("/start", StringComparison.OrdinalIgnoreCase) &&
            !text.StartsWith("/myid", StringComparison.OrdinalIgnoreCase))
            return;

        string? tgUsername = null;
        if (message.TryGetProperty("from", out var from) &&
            from.TryGetProperty("username", out var usernameProp))
        {
            tgUsername = usernameProp.GetString();
        }

        var normalized = TelegramUsernameHelper.Normalize(tgUsername);

        if (normalized == null)
        {
            await SendMessageAsync(_options.Client, chatId.ToString(),
                "\ud83c\udf3f <b>BestGuest</b>\n\n" +
                "У вас не встановлено <b>@username</b> в Telegram.\n\n" +
                "Відкрийте Telegram → Налаштування → Ім'я користувача, створіть username, " +
                "потім знову напишіть /start у цьому боті.",
                null, cancellationToken);
            return;
        }

        var link = await db.TelegramClientLinks.FirstOrDefaultAsync(l => l.Username == normalized, cancellationToken);
        if (link == null)
        {
            link = new TelegramClientLink { Username = normalized, ChatId = chatId };
            db.TelegramClientLinks.Add(link);
        }
        else
        {
            link.ChatId = chatId;
            link.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);

        var display = TelegramUsernameHelper.Display(normalized);
        await SendMessageAsync(_options.Client, chatId.ToString(),
            "\ud83c\udf3f <b>BestGuest</b>\n\n" +
            $"Ваш Telegram: <b>{display}</b>\n\n" +
            $"При оформленні замовлення на сайті вкажіть <b>{display}</b> у полі Telegram.\n\n" +
            "Ви отримуватимете статуси: в обробці, готується, відправлено, виконано.",
            null, cancellationToken);
    }

    public async Task AnswerCallbackQueryAsync(string botToken, string callbackQueryId, string text, CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient();
        var url = $"https://api.telegram.org/bot{botToken}/answerCallbackQuery";
        var payload = new Dictionary<string, string>
        {
            ["callback_query_id"] = callbackQueryId,
            ["text"] = text,
            ["show_alert"] = "false"
        };
        await client.PostAsync(url, new FormUrlEncodedContent(payload), cancellationToken);
    }

    private async Task SendMessageAsync(
        TelegramBotSettings bot,
        string chatId,
        string text,
        object? replyMarkup,
        CancellationToken cancellationToken)
    {
        if (!bot.Enabled || string.IsNullOrWhiteSpace(bot.BotToken) || string.IsNullOrWhiteSpace(chatId))
        {
            _logger.LogWarning("Telegram send skipped.");
            return;
        }

        var client = _httpClientFactory.CreateClient();
        var url = $"https://api.telegram.org/bot{bot.BotToken}/sendMessage";

        var body = new Dictionary<string, object>
        {
            ["chat_id"] = chatId,
            ["text"] = text,
            ["parse_mode"] = "HTML"
        };

        if (replyMarkup != null)
            body["reply_markup"] = replyMarkup;

        var json = JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });

        try
        {
            var response = await client.PostAsync(url, new StringContent(json, System.Text.Encoding.UTF8, "application/json"), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Telegram error: {Err}", err);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Telegram send failed");
        }
    }
}
