using Microsoft.EntityFrameworkCore;
using BestGuest.Models;

//Керування зв'язком
//Розняснюємо йому що клас Product - таблиця в базі
namespace BestGuest.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        //Сам зв'язок
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<TelegramClientLink> TelegramClientLinks { get; set; }
    }
}
