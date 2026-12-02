using System.Text.RegularExpressions;
using BestGuest.Models;
using BestGuest.Services;
using Microsoft.EntityFrameworkCore;

namespace BestGuest.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Farmer> Farmers { get; set; } = null!;
        public DbSet<ProductCategory> ProductCategories { get; set; } = null!;
        public DbSet<ProductUnit> ProductUnits { get; set; } = null!;
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<Customer> Customers { get; set; } = null!;
        public DbSet<OrderStatus> OrderStatuses { get; set; } = null!;
        public DbSet<Order> Orders { get; set; } = null!;
        public DbSet<OrderItem> OrderItems { get; set; } = null!;
        public DbSet<OrderStatusHistory> OrderStatusHistory { get; set; } = null!;
        public DbSet<TelegramClientLink> TelegramClientLinks { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // ---------- Farmers ----------
            b.Entity<Farmer>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
                e.Property(x => x.Phone).HasMaxLength(20);
                e.Property(x => x.Region).HasMaxLength(100);
                e.Property(x => x.TelegramChatId).HasMaxLength(32);
                e.HasIndex(x => x.Name).IsUnique();
            });

            // ---------- Довідники ----------
            b.Entity<ProductCategory>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(50).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
                e.HasData(
                    new ProductCategory { Id = 1, Name = ProductCategories_Vegetables },
                    new ProductCategory { Id = 2, Name = ProductCategories_Fruits },
                    new ProductCategory { Id = 3, Name = ProductCategories_Dairy },
                    new ProductCategory { Id = 4, Name = ProductCategories_Honey });
            });

            b.Entity<ProductUnit>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(20).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
                e.HasData(
                    new ProductUnit { Id = 1, Name = BestGuest.ProductUnits.Kg },
                    new ProductUnit { Id = 2, Name = BestGuest.ProductUnits.Liter },
                    new ProductUnit { Id = 3, Name = BestGuest.ProductUnits.Piece },
                    new ProductUnit { Id = 4, Name = BestGuest.ProductUnits.Jar });
            });

            b.Entity<OrderStatus>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(30).IsRequired();
                e.HasIndex(x => x.Name).IsUnique();
                e.HasData(
                    new OrderStatus { Id = 1, Name = Services.OrderStatuses.InProcessing, SortOrder = 1 },
                    new OrderStatus { Id = 2, Name = Services.OrderStatuses.Preparing, SortOrder = 2 },
                    new OrderStatus { Id = 3, Name = Services.OrderStatuses.Shipped, SortOrder = 3 },
                    new OrderStatus { Id = 4, Name = Services.OrderStatuses.Completed, SortOrder = 4 });
            });

            // ---------- Products ----------
            b.Entity<Product>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(150).IsRequired();
                e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
                e.Property(x => x.ImageUrl).HasMaxLength(500);
                e.Property(x => x.Price).HasPrecision(12, 2);
                e.Property(x => x.Quantity).HasPrecision(12, 3);

                e.HasOne(x => x.Farmer).WithMany(f => f.Products)
                    .HasForeignKey(x => x.FarmerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CategoryRef).WithMany(c => c.Products)
                    .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(x => x.UnitRef).WithMany(u => u.Products)
                    .HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.SetNull);

                e.HasIndex(x => x.FarmerId);
                e.HasIndex(x => x.CategoryId);

                e.ToTable(t =>
                {
                    t.HasCheckConstraint("ck_products_price", "price > 0");
                    t.HasCheckConstraint("ck_products_quantity", "quantity >= 0");
                });
            });

            // ---------- Customers ----------
            b.Entity<Customer>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
                e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
                e.Property(x => x.TelegramUsername).HasMaxLength(64);
                e.HasIndex(x => x.Phone).IsUnique();
            });

            // ---------- Orders ----------
            b.Entity<Order>(e =>
            {
                e.Property(x => x.TotalPrice).HasPrecision(12, 2);
                e.HasOne(x => x.Customer).WithMany(c => c.Orders)
                    .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.StatusRef).WithMany()
                    .HasForeignKey(x => x.StatusId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.CreatedAt);
                e.HasIndex(x => x.CustomerId);
                e.HasIndex(x => x.StatusId);
                e.ToTable(t => t.HasCheckConstraint("ck_orders_total", "total_price >= 0"));
            });

            b.Entity<OrderItem>(e =>
            {
                e.Property(x => x.Quantity).HasPrecision(12, 3);
                e.Property(x => x.UnitPrice).HasPrecision(12, 2);
                e.HasOne(x => x.Order).WithMany(o => o.OrderItems)
                    .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Product).WithMany()
                    .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.OrderId);
                e.HasIndex(x => x.ProductId);
                e.HasIndex(x => new { x.OrderId, x.ProductId }).IsUnique();
                e.ToTable(t =>
                {
                    t.HasCheckConstraint("ck_order_items_quantity", "quantity > 0");
                    t.HasCheckConstraint("ck_order_items_price", "unit_price >= 0");
                });
            });

            b.Entity<OrderStatusHistory>(e =>
            {
                e.HasOne(x => x.Order).WithMany(o => o.History)
                    .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.Status).WithMany()
                    .HasForeignKey(x => x.StatusId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.OrderId);
            });

            b.Entity<TelegramClientLink>(e =>
            {
                e.Property(x => x.Username).HasMaxLength(64).IsRequired();
                e.HasIndex(x => x.Username).IsUnique();
            });

            ApplySnakeCaseNames(b);
        }

        // Значення категорій беремо з існуючих констант
        private const string ProductCategories_Vegetables = BestGuest.ProductCategories.Vegetables;
        private const string ProductCategories_Fruits = BestGuest.ProductCategories.Fruits;
        private const string ProductCategories_Dairy = BestGuest.ProductCategories.Dairy;
        private const string ProductCategories_Honey = BestGuest.ProductCategories.Honey;

        /// <summary>Імена таблиць і стовпців у snake_case — зручно писати SQL вручну.</summary>
        private static void ApplySnakeCaseNames(ModelBuilder b)
        {
            foreach (var entity in b.Model.GetEntityTypes())
            {
                var table = entity.GetTableName();
                if (table != null)
                    entity.SetTableName(ToSnake(table));

                foreach (var property in entity.GetProperties())
                    property.SetColumnName(ToSnake(property.GetColumnName()));
            }
        }

        private static string ToSnake(string name)
            => Regex.Replace(name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant();
    }
}
