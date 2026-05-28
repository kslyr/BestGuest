namespace BestGuest.Data
{
    public class Order
    {
        public int Id { get; set; }

        // Дані клієнта
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;

        /// <summary>Telegram @username клієнта (без символу @).</summary>
        public string? CustomerTelegramUsername { get; set; }

        // Список товарів (один великий текст для простоти)
        public string Items { get; set; } = string.Empty;

        public decimal TotalPrice { get; set; }

        //Статус!
        public string Status { get; set; } = "Нове";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
