using BestGuest.Data;
using Microsoft.EntityFrameworkCore;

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
        var status = await _db.OrderStatuses.FirstOrDefaultAsync(s => s.Name == newStatus, cancellationToken);
        if (status == null)
            return (false, "Невідомий статус");

        var order = await _db.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order == null)
            return (false, "Замовлення не знайдено");

        order.StatusId = status.Id;
        order.StatusRef = status;
        // Історію статусів веде тригер у БД (trg_orders_status_log).
        await _db.SaveChangesAsync(cancellationToken);

        await _telegram.NotifyClientByUsernameAsync(
            _db,
            order.CustomerTelegramUsername,
            OrderStatusMessages.ForClient(order.Id, status.Name, order.CustomerName),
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
