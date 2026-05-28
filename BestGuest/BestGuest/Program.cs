using System.Text.Json;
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
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var changed = false;
    foreach (var product in db.Products.ToList())
    {
        if (string.IsNullOrWhiteSpace(product.Category))
        {
            var resolved = ProductCategories.Resolve(null, product.Name);
            if (resolved != ProductCategories.All)
            {
                product.Category = resolved;
                changed = true;
            }
        }

        if (string.IsNullOrWhiteSpace(product.Unit))
        {
            product.Unit = ProductUnits.Resolve(product.Category, product.Name);
            changed = true;
        }
    }
    if (changed)
        db.SaveChanges();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.MapGet("/api/productsapi", (AppDbContext db) => Results.Ok(db.Products.Where(p => p.Quantity > 0).ToList()));

app.MapPost("/api/send-order", async (HttpContext context, AppDbContext db, OrderStatusService orderStatus, TelegramNotificationService telegram) =>
{
    using var reader = new StreamReader(context.Request.Body);
    var body = await reader.ReadToEndAsync();

    string customerName = "\u041f\u043e\u043a\u0443\u043f\u0435\u0446\u044c";
    string customerPhone = "";
    string? customerTelegram = null;
    string itemsText = body;
    decimal totalPrice = 0;
    SubmitOrderRequest? request = null;

    if (body.TrimStart().StartsWith('{'))
    {
        request = JsonSerializer.Deserialize<SubmitOrderRequest>(body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (request != null)
        {
            customerName = string.IsNullOrWhiteSpace(request.CustomerName) ? customerName : request.CustomerName.Trim();
            customerPhone = request.CustomerPhone?.Trim() ?? "";
            customerTelegram = TelegramUsernameHelper.Normalize(request.CustomerTelegramUsername);
            itemsText = request.ItemsText ?? body;
            totalPrice = request.TotalPrice;
        }
    }

    var newOrder = new Order
    {
        CustomerName = customerName,
        CustomerPhone = customerPhone,
        CustomerTelegramUsername = customerTelegram,
        Items = itemsText,
        TotalPrice = totalPrice,
        Status = OrderStatuses.InProcessing,
        CreatedAt = DateTime.Now
    };

    db.Orders.Add(newOrder);

    if (request?.Items != null && request.Items.Count > 0)
    {
        var productIds = request.Items.Select(i => i.Id).ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();
        foreach (var item in request.Items)
        {
            var product = products.FirstOrDefault(p => p.Id == item.Id);
            if (product != null)
            {
                product.Quantity = Math.Max(0, product.Quantity - item.Quantity);
            }
        }
    }

    await db.SaveChangesAsync();

    await orderStatus.NotifyFarmerAboutNewOrderAsync(newOrder);

    var clientNotified = await orderStatus.NotifyClientAboutNewOrderAsync(newOrder);

    return Results.Ok(new
    {
        orderId = newOrder.Id,
        clientNotified,
        telegramUsername = TelegramUsernameHelper.Display(customerTelegram)
    });
});

app.MapPost("/api/update-status", async (int id, string newStatus, OrderStatusService orderStatus) =>
{
    var (success, error) = await orderStatus.UpdateStatusAsync(id, newStatus);
    return success ? Results.Ok() : Results.NotFound(error);
}).RequireAuthorization();

app.Run();
