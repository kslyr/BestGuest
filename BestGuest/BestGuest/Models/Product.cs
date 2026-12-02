using System.ComponentModel.DataAnnotations.Schema;
using BestGuest.Data;

namespace BestGuest.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal Quantity { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }

        public int FarmerId { get; set; }
        public Farmer? Farmer { get; set; }

        public int? CategoryId { get; set; }
        public ProductCategory? CategoryRef { get; set; }

        public int? UnitId { get; set; }
        public ProductUnit? UnitRef { get; set; }

        // ---- Зручні властивості для сторінок (у БД не зберігаються) ----
        [NotMapped] public string FarmerName => Farmer?.Name ?? string.Empty;
        [NotMapped] public string? Category => CategoryRef?.Name;
        [NotMapped] public string? Unit => UnitRef?.Name;
    }
}
