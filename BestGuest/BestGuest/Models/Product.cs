using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;

//Специфікація товару
//Типу анкета для внесення товарів щоб потрапити на бдшку
namespace BestGuest.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Description { get; set; }
        public string FarmerName { get; set; }
        public string? ImageUrl { get; set; }
        public string? Category { get; set; }

        /// <summary>Одиниця виміру: кг, л, шт, банка.</summary>
        public string? Unit { get; set; }
    }
}
