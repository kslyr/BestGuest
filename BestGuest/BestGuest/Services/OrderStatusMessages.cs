using System.Net;

namespace BestGuest.Services;

public static class OrderStatusMessages
{
    public static string ForClient(int orderId, string status, string customerName)
    {
        customerName = WebUtility.HtmlEncode(customerName);
        return status switch
        {
            "Нове" or "В обробці" =>
                $"🛒 Замовлення №{orderId} оформлено!\n\n" +
                $"Статус: в обробці.\n" +
                $"Очікуйте дзвінка від фермера.\n\n" +
                $"Дякуємо, {customerName}!",

            "Готується" =>
                $"⏳ Замовлення №{orderId}\n\n" +
                $"Статус: готується.\n" +
                $"Фермер готує ваше замовлення — очікуйте оновлення або дзвінок.",

            "Відправлено" =>
                $"🚚 Замовлення №{orderId}\n\n" +
                $"Статус: відправлено.\n" +
                $"Замовлення в дорозі — очікуйте доставку або дзвінок від фермера.",

            "Виконано" =>
                $"✅ Замовлення №{orderId}\n\n" +
                $"Статус: виконано.\n" +
                $"Дякуємо за покупку! Будемо раді бачити вас знову 🌿",

            _ =>
                $"📦 Замовлення №{orderId}\n\nСтатус: {status}"
        };
    }

    public static string ForFarmer(int orderId, string status, string customerName, string customerPhone, string items, decimal total)
    {
        customerName = WebUtility.HtmlEncode(customerName);
        customerPhone = WebUtility.HtmlEncode(customerPhone);
        items = WebUtility.HtmlEncode(items);
        return status switch
        {
            "Нове" or "В обробці" =>
                $"🆕 НОВЕ ЗАМОВЛЕННЯ №{orderId}\n" +
                $"-------------------------\n" +
                $"👤 {customerName}\n" +
                $"📞 {customerPhone}\n\n" +
                $"{items}\n\n" +
                $"💰 Разом: {total:F2} грн\n" +
                $"Статус: {status}",

            _ =>
                $"📦 Замовлення №{orderId}\nСтатус змінено: {status}\n👤 {customerName}\n📞 {customerPhone}"
        };
    }
}
