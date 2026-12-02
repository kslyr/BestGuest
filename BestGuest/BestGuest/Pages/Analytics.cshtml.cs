using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BestGuest.Data;

namespace BestGuest.Pages
{
    /// <summary>Інформаційно-пошукові запити: сирі SQL-запити до PostgreSQL з виводом результату таблицею.</summary>
    [Authorize]
    public class AnalyticsModel : PageModel
    {
        private readonly AppDbContext _context;

        public AnalyticsModel(AppDbContext context)
        {
            _context = context;
        }

        public List<ReportResult> Reports { get; set; } = new();

        public async Task OnGetAsync()
        {
            foreach (var def in Definitions)
                Reports.Add(await RunAsync(def));
        }

        private async Task<ReportResult> RunAsync(ReportDefinition def)
        {
            var result = new ReportResult { Definition = def };

            var connection = _context.Database.GetDbConnection();
            var wasClosed = connection.State != ConnectionState.Open;
            try
            {
                if (wasClosed)
                    await connection.OpenAsync();

                await using var command = connection.CreateCommand();
                command.CommandText = def.Sql;

                await using var reader = await command.ExecuteReaderAsync();
                for (var i = 0; i < reader.FieldCount; i++)
                    result.Columns.Add(reader.GetName(i));

                while (await reader.ReadAsync())
                {
                    var row = new List<string>();
                    for (var i = 0; i < reader.FieldCount; i++)
                        row.Add(Format(reader.IsDBNull(i) ? null : reader.GetValue(i)));
                    result.Rows.Add(row);
                }
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }
            finally
            {
                if (wasClosed)
                    await connection.CloseAsync();
            }

            return result;
        }

        private static string Format(object? value) => value switch
        {
            null => "—",
            decimal d => d.ToString("N2", CultureInfo.GetCultureInfo("uk-UA")),
            DateTime dt => dt.Kind == DateTimeKind.Unspecified
                ? dt.ToString("dd.MM.yyyy")
                : dt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
            TimeSpan ts => $"{(int)ts.TotalHours} год {ts.Minutes} хв",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
        };

        // ------------------------------------------------------------------
        //  Визначення звітів. Кожен запит демонструє окремі можливості SQL.
        // ------------------------------------------------------------------
        private static readonly List<ReportDefinition> Definitions = new()
        {
            new ReportDefinition(
                "1. Виторг за фермерами",
                "З'єднання 4 таблиць (JOIN), групування (GROUP BY), агрегатні функції SUM та COUNT.",
                @"SELECT f.name                                   AS ""Фермер"",
       COUNT(DISTINCT o.id)                       AS ""Замовлень"",
       SUM(oi.quantity)                           AS ""Продано, од."",
       SUM(oi.quantity * oi.unit_price)           AS ""Виторг, грн""
FROM farmers f
JOIN products p      ON p.farmer_id = f.id
JOIN order_items oi  ON oi.product_id = p.id
JOIN orders o        ON o.id = oi.order_id
GROUP BY f.id, f.name
ORDER BY ""Виторг, грн"" DESC"),

            new ReportDefinition(
                "2. Топ-5 найпопулярніших товарів",
                "Групування, сортування та обмеження вибірки (ORDER BY ... LIMIT).",
                @"SELECT p.name                                   AS ""Товар"",
       SUM(oi.quantity)                           AS ""Продано, од."",
       SUM(oi.quantity * oi.unit_price)           AS ""Виторг, грн""
FROM order_items oi
JOIN products p ON p.id = oi.product_id
GROUP BY p.id, p.name
ORDER BY SUM(oi.quantity) DESC
LIMIT 5"),

            new ReportDefinition(
                "3. Постійні покупці (2 і більше замовлень)",
                "Фільтрація груп умовою HAVING.",
                @"SELECT c.name                                   AS ""Покупець"",
       c.phone                                    AS ""Телефон"",
       COUNT(o.id)                                AS ""Замовлень"",
       SUM(o.total_price)                         AS ""Загальна сума, грн""
FROM customers c
JOIN orders o ON o.customer_id = c.id
GROUP BY c.id, c.name, c.phone
HAVING COUNT(o.id) >= 2
ORDER BY ""Загальна сума, грн"" DESC"),

            new ReportDefinition(
                "4. Товари, які жодного разу не замовляли",
                "Підзапит з умовою NOT EXISTS.",
                @"SELECT p.name                                   AS ""Товар"",
       f.name                                     AS ""Фермер"",
       p.quantity                                 AS ""Залишок""
FROM products p
JOIN farmers f ON f.id = p.farmer_id
WHERE NOT EXISTS (SELECT 1 FROM order_items oi WHERE oi.product_id = p.id)
ORDER BY p.name"),

            new ReportDefinition(
                "5. Замовлення за статусами",
                "LEFT JOIN зі словником статусів: статуси без замовлень теж потрапляють у результат.",
                @"SELECT s.name                                   AS ""Статус"",
       COUNT(o.id)                                AS ""Замовлень"",
       COALESCE(SUM(o.total_price), 0)            AS ""Сума, грн""
FROM order_statuses s
LEFT JOIN orders o ON o.status_id = s.id
GROUP BY s.id, s.name, s.sort_order
ORDER BY s.sort_order"),

            new ReportDefinition(
                "6. Динаміка продажів за днями",
                "Функція date_trunc, середнє значення AVG (середній чек).",
                @"SELECT date_trunc('day', o.created_at)::date    AS ""День"",
       COUNT(*)                                   AS ""Замовлень"",
       SUM(o.total_price)                         AS ""Виторг, грн"",
       ROUND(AVG(o.total_price), 2)               AS ""Середній чек, грн""
FROM orders o
GROUP BY 1
ORDER BY 1 DESC"),

            new ReportDefinition(
                "7. Залишки на складі за категоріями",
                "LEFT JOIN, SUM по залишках, умовне відображення відсутньої категорії (COALESCE).",
                @"SELECT COALESCE(c.name, 'без категорії')       AS ""Категорія"",
       COUNT(p.id)                                AS ""Товарів"",
       ROUND(SUM(p.price * p.quantity), 2)        AS ""Вартість залишків, грн""
FROM products p
LEFT JOIN product_categories c ON c.id = p.category_id
GROUP BY c.name
ORDER BY 3 DESC"),

            new ReportDefinition(
                "8. Журнал змін статусів (останні 15)",
                "З'єднання історії зі словником статусів, сортування за часом.",
                @"SELECT h.order_id                               AS ""Замовлення №"",
       s.name                                     AS ""Статус"",
       h.changed_at                               AS ""Час зміни""
FROM order_status_history h
JOIN order_statuses s ON s.id = h.status_id
ORDER BY h.changed_at DESC
LIMIT 15"),
        };
    }

    public record ReportDefinition(string Title, string Description, string Sql);

    public class ReportResult
    {
        public ReportDefinition Definition { get; set; } = null!;
        public List<string> Columns { get; set; } = new();
        public List<List<string>> Rows { get; set; } = new();
        public string? Error { get; set; }
    }
}
