using System.Text.Json;
using BestGuest.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BestGuest.Services;

/// <summary>
/// Опитування Telegram (getUpdates) — працює на localhost без публічного сайту.
/// </summary>
public class TelegramPollingService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly TelegramOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TelegramPollingService> _logger;

    private readonly Dictionary<string, int> _lastFailure = new();

    private long _farmerOffset;
    private long _clientOffset;

    public TelegramPollingService(
        IServiceProvider services,
        IOptions<TelegramOptions> options,
        IHttpClientFactory httpClientFactory,
        ILogger<TelegramPollingService> logger)
    {
        _services = services;
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await DeleteWebhookIfNeededAsync(_options.Farmer.BotToken, stoppingToken);
        await DeleteWebhookIfNeededAsync(_options.Client.BotToken, stoppingToken);

        _logger.LogInformation("Telegram polling started (farmer + client bots).");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (_options.Farmer.Enabled && !string.IsNullOrWhiteSpace(_options.Farmer.BotToken))
                    _farmerOffset = await PollBotAsync(_options.Farmer.BotToken, _farmerOffset, isFarmer: true, stoppingToken);

                if (_options.Client.Enabled && !string.IsNullOrWhiteSpace(_options.Client.BotToken))
                    _clientOffset = await PollBotAsync(_options.Client.BotToken, _clientOffset, isFarmer: false, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Telegram polling error");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task<long> PollBotAsync(string token, long offset, bool isFarmer, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        var url = $"https://api.telegram.org/bot{token}/getUpdates?offset={offset}&timeout=0";

        var botName = isFarmer ? "farmer" : "client";

        using var response = await client.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            // Пишемо в лог лише при зміні помилки, щоб не засмічувати консоль кожні 2 секунди.
            if (!_lastFailure.TryGetValue(botName, out var last) || last != status)
            {
                _lastFailure[botName] = status;
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Telegram {Bot} bot: getUpdates повернув {Status}. Відповідь: {Body}", botName, status, body);
            }
            return offset;
        }

        if (_lastFailure.Remove(botName))
            _logger.LogInformation("Telegram {Bot} bot: з'єднання відновлено.", botName);

        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        if (!doc.RootElement.TryGetProperty("result", out var results))
            return offset;

        foreach (var update in results.EnumerateArray())
        {
            if (update.TryGetProperty("update_id", out var updateId))
                offset = updateId.GetInt64() + 1;

            if (isFarmer)
                await HandleFarmerUpdateAsync(update, cancellationToken);
            else
                await HandleClientUpdateAsync(update, cancellationToken);
        }

        return offset;
    }

    private async Task HandleFarmerUpdateAsync(JsonElement update, CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var telegram = scope.ServiceProvider.GetRequiredService<TelegramNotificationService>();
        var orderStatus = scope.ServiceProvider.GetRequiredService<OrderStatusService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (update.TryGetProperty("callback_query", out var callback))
        {
            await HandleFarmerCallbackAsync(callback, orderStatus, telegram, cancellationToken);
            return;
        }

        if (!update.TryGetProperty("message", out var message))
            return;

        if (!IsFarmerChat(message))
            return;

        var text = message.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "";

        if (text.StartsWith("/orders", StringComparison.OrdinalIgnoreCase))
        {
            var orders = await db.Orders.OrderByDescending(o => o.CreatedAt).Take(10).ToListAsync(cancellationToken);
            if (orders.Count == 0)
            {
                await telegram.NotifyFarmerAsync("📭 Замовлень поки немає.", cancellationToken);
                return;
            }

            var list = "📦 Останні замовлення:\n\n";
            foreach (var o in orders)
                list += $"№{o.Id} — {o.Status} — {o.CustomerName}\n";

            list += "\nНатисніть кнопки під повідомленням про нове замовлення, щоб змінити статус.";
            await telegram.NotifyFarmerAsync(list, cancellationToken);
            return;
        }

        if (text.StartsWith("/start", StringComparison.OrdinalIgnoreCase) || text.StartsWith("/help", StringComparison.OrdinalIgnoreCase))
        {
            await telegram.NotifyFarmerAsync(
                "🌿 <b>BestGuest — бот фермера</b>\n\n" +
                "Ви отримуєте нові замовлення з сайту.\n" +
                "Під кожним замовленням — кнопки зміни статусу.\n\n" +
                "Команди:\n" +
                "/orders — список останніх замовлень\n\n" +
                "Статуси також можна змінювати на сайті: Адмінка → Замовлення.",
                cancellationToken);
        }
    }

    private async Task HandleFarmerCallbackAsync(
        JsonElement callback,
        OrderStatusService orderStatus,
        TelegramNotificationService telegram,
        CancellationToken cancellationToken)
    {
        if (!callback.TryGetProperty("from", out _))
            return;

        if (callback.TryGetProperty("message", out var msg) && !IsFarmerChat(msg))
            return;

        var data = callback.TryGetProperty("data", out var d) ? d.GetString() ?? "" : "";
        var callbackId = callback.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;

        // ord:12:ready
        if (!data.StartsWith("ord:", StringComparison.Ordinal))
            return;

        var parts = data.Split(':');
        if (parts.Length != 3 || !int.TryParse(parts[1], out var orderId))
            return;

        var status = OrderStatuses.FromCallbackCode(parts[2]);
        if (status == null)
            return;

        var (success, error) = await orderStatus.UpdateStatusAsync(orderId, status, cancellationToken);

        if (callbackId != null)
        {
            await telegram.AnswerCallbackQueryAsync(
                _options.Farmer.BotToken,
                callbackId,
                success ? $"Замовлення №{orderId}: {status}" : error ?? "Помилка",
                cancellationToken);
        }

        if (success)
        {
            await telegram.NotifyFarmerAsync(
                $"✅ Замовлення №{orderId} → <b>{status}</b>\nКлієнту надіслано сповіщення (якщо вказано Telegram).",
                cancellationToken);
        }
    }

    private bool IsFarmerChat(JsonElement message)
    {
        if (!message.TryGetProperty("chat", out var chat) || !chat.TryGetProperty("id", out var chatId))
            return false;

        var expected = _options.Farmer.ChatId?.Trim();
        if (string.IsNullOrEmpty(expected))
            return true;

        return chatId.GetInt64().ToString() == expected;
    }

    private async Task DeleteWebhookIfNeededAsync(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
            return;

        var client = _httpClientFactory.CreateClient();
        await client.GetAsync($"https://api.telegram.org/bot{token}/deleteWebhook", cancellationToken);
    }

    private async Task HandleClientUpdateAsync(JsonElement update, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Telegram client bot: отримано оновлення.");
        using var scope = _services.CreateScope();
        var telegram = scope.ServiceProvider.GetRequiredService<TelegramNotificationService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await telegram.HandleClientMessageAsync(db, update, cancellationToken);
    }
}
