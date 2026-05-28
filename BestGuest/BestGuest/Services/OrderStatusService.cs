using BestGuest.Data;

namespace BestGuest.Services;

public class OrderStatusService
{
    private readonly AppDbContext _db;
    private readonly TelegramNotificationService _telegram;

    public OrderStatusService(AppDbContext db, TelegramNotificationService telegram)
    {
        _db = db;
        _telegram = telegram;
    }

    public async Task<(bool Success, string? Error)> UpdateStatusAsync(int orderId, string newStatus, CancellationToken cancellationToken = default)
    {
        var order = await _db.Orders.FindAsync([orderId], cancellationToken);
        if (order == null)
            return (false, "Замовлення не знайдено");

        order.Status = newStatus;
        await _db.SaveChangesAsync(cancellationToken);

        await _telegram.NotifyClientByUsernameAsync(
            _db,
            order.CustomerTelegramUsername,
            OrderStatusMessages.ForClient(order.Id, newStatus, order.CustomerName),
            cancellationToken);

        return (true, null);
    }

    public async Task<bool> NotifyClientAboutNewOrderAsync(Order order, CancellationToken cancellationToken = default)
    {
        return await _telegram.NotifyClientByUsernameAsync(
            _db,
            order.CustomerTelegramUsername,
            OrderStatusMessages.ForClient(order.Id, order.Status, order.CustomerName),
            cancellationToken);
    }

    public async Task NotifyFarmerAboutNewOrderAsync(Order order, CancellationToken cancellationToken = default)
    {
        var text = OrderStatusMessages.ForFarmer(
            order.Id,
            order.Status,
            order.CustomerName,
            order.CustomerPhone,
            order.Items,
            order.TotalPrice);

        await _telegram.NotifyFarmerNewOrderAsync(order.Id, text, cancellationToken);
    }
}
