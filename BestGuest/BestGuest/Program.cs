using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using BestGuest;
using BestGuest.Data;
using BestGuest.Models;
using BestGuest.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddHttpClient();
builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection(TelegramOptions.SectionName));
builder.Services.AddScoped<TelegramNotificationService>();
builder.Services.AddScoped<OrderStatusService>();
builder.Services.AddHostedService<TelegramPollingService>();

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options => options.LoginPath = "/Login");

builder.Services.AddAuthorization();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Створюємо схему БД (якщо її ще немає) і наповнюємо демо-даними.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await ApplySqlScriptAsync(db, "02_views_functions_triggers.sql", app.Logger);
    await DbSeeder.SeedAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// У Docker-контейнері працюємо по http, редірект на https не потрібен.
if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") != "true")
    app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

// Публічний каталог: плоский JSON (форма та сама, що очікує JavaScript у Catalog.cshtml).
app.MapGet("/api/productsapi", async (AppDbContext db) =>
{
    var products = await db.Products
        .AsNoTracking()
        .Where(p => p.Quantity > 0)
        .OrderBy(p => p.Name)
        .Select(p => new
        {
            p.Id,
            p.Name,
            p.Price,
            p.Quantity,
            p.Description,
            p.ImageUrl,
            FarmerName = p.Farmer!.Name,
            Category = p.CategoryRef != null ? p.CategoryRef.Name : null,
            Unit = p.UnitRef != null ? p.UnitRef.Name : null
        })
        .ToListAsync();
    return Results.Ok(products);
});

// Оформлення замовлення: ціни та суму рахує СЕРВЕР, списання залишків і створення замовлення — в одній транзакції.
app.MapPost("/api/send-order", async (SubmitOrderRequest request, AppDbContext db, OrderStatusService orderStatus) =>
{
    var name = request.CustomerName?.Trim() ?? "";
    var phone = Regex.Replace(request.CustomerPhone ?? "", @"[^\d+]", "");

    if (name.Length == 0 || name.Length > 100)
        return Results.BadRequest(new { error = "Вкажіть ім'я (до 100 символів)." });
    if (!Regex.IsMatch(phone, @"^\+?\d{10,15}$"))
        return Results.BadRequest(new { error = "Вкажіть коректний номер телефону." });
    if (request.Items == null || request.Items.Count == 0)
        return Results.BadRequest(new { error = "Кошик порожній." });

    var lines = request.Items
        .GroupBy(i => i.Id)
        .Select(g => new { Id = g.Key, Qty = g.Sum(x => x.Quantity) })
        .ToList();

    if (lines.Any(l => l.Qty <= 0 || l.Qty > 1000))
        return Results.BadRequest(new { error = "Некоректна кількість товару." });

    var ids = lines.Select(l => l.Id).ToList();
    var products = await db.Products
        .Include(p => p.UnitRef)
        .Where(p => ids.Contains(p.Id))
        .ToListAsync();

    if (products.Count != ids.Count)
        return Results.BadRequest(new { error = "Один із товарів більше недоступний." });

    var status = await db.OrderStatuses.FirstAsync(s => s.Name == OrderStatuses.InProcessing);
    var telegram = TelegramUsernameHelper.Normalize(request.CustomerTelegramUsername);

    await using var tx = await db.Database.BeginTransactionAsync();

    var order = new Order { StatusId = status.Id, StatusRef = status, CreatedAt = DateTime.UtcNow };
    decimal total = 0;

    foreach (var line in lines)
    {
        var product = products.First(p => p.Id == line.Id);
        var qty = line.Qty;
        var productId = product.Id;

        // Атомарне списання: спрацює лише якщо залишку достатньо (захист від гонки двох замовлень).
        var affected = await db.Products
            .Where(p => p.Id == productId && p.Quantity >= qty)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Quantity, p => p.Quantity - qty));

        if (affected == 0)
        {
            await tx.RollbackAsync();
            return Results.Conflict(new { error = $"Недостатньо товару «{product.Name}» на складі." });
        }

        order.OrderItems.Add(new OrderItem { Product = product, Quantity = qty, UnitPrice = product.Price });
        total += qty * product.Price;
    }

    order.TotalPrice = Math.Round(total, 2);

    var customer = await db.Customers.FirstOrDefaultAsync(c => c.Phone == phone);
    if (customer == null)
    {
        customer = new Customer { Name = name, Phone = phone, TelegramUsername = telegram };
        db.Customers.Add(customer);
    }
    else
    {
        customer.Name = name;
        if (telegram != null)
            customer.TelegramUsername = telegram;
    }

    order.Customer = customer;
    // Запис в order_status_history створює тригер trg_orders_status_log на боці БД.

    db.Orders.Add(order);
    await db.SaveChangesAsync();
    await tx.CommitAsync();

    await orderStatus.NotifyFarmerAboutNewOrderAsync(order);
    var clientNotified = await orderStatus.NotifyClientAboutNewOrderAsync(order);

    return Results.Ok(new
    {
        orderId = order.Id,
        total = order.TotalPrice,
        clientNotified,
        telegramUsername = TelegramUsernameHelper.Display(customer.TelegramUsername)
    });
});

app.MapPost("/api/update-status", async (int id, string newStatus, OrderStatusService orderStatus) =>
{
    var (success, error) = await orderStatus.UpdateStatusAsync(id, newStatus);
    return success ? Results.Ok() : Results.NotFound(error);
}).RequireAuthorization();

app.Run();

// Виконує SQL-скрипт (представлення, функції, тригери) із папки Sql поруч із застосунком.
static async Task ApplySqlScriptAsync(AppDbContext db, string fileName, ILogger logger)
{
    var path = Path.Combine(AppContext.BaseDirectory, "Sql", fileName);
    if (!File.Exists(path))
    {
        logger.LogWarning("SQL-скрипт {Path} не знайдено — тригер, функції та представлення не створено.", path);
        return;
    }

    var connection = db.Database.GetDbConnection();
    var wasClosed = connection.State != System.Data.ConnectionState.Open;
    if (wasClosed)
        await connection.OpenAsync();
    try
    {
        await using var command = connection.CreateCommand();
        command.CommandText = await File.ReadAllTextAsync(path);
        await command.ExecuteNonQueryAsync();
        logger.LogInformation("SQL-скрипт {File} застосовано (тригер, функції, представлення).", fileName);
    }
    finally
    {
        if (wasClosed)
            await connection.CloseAsync();
    }
}
