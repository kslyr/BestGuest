using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BestGuest.Data;
using BestGuest.Models;

namespace BestGuest.Pages
{
    [Authorize] // Тільки для авторизованих (фермер/адмін)
    public class ProductsModel : PageModel
    {
        private readonly AppDbContext _context;

        public ProductsModel(AppDbContext context)
        {
            _context = context;
        }

        public List<Product> Products { get; set; } = new();

        [BindProperty]
        public ProductInput NewProduct { get; set; } = new();

        public async Task OnGetAsync()
        {
            await LoadProductsAsync();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadProductsAsync();
                return Page();
            }

            var farmerName = NewProduct.FarmerName.Trim();
            var categoryName = NewProduct.Category?.Trim();
            var unitName = string.IsNullOrWhiteSpace(NewProduct.Unit)
                ? ProductUnits.Resolve(categoryName, NewProduct.Name)
                : NewProduct.Unit.Trim();

            var farmer = await _context.Farmers.FirstOrDefaultAsync(f => f.Name == farmerName)
                         ?? _context.Farmers.Add(new Farmer { Name = farmerName }).Entity;

            var category = string.IsNullOrEmpty(categoryName)
                ? null
                : await _context.ProductCategories.FirstOrDefaultAsync(c => c.Name == categoryName)
                  ?? _context.ProductCategories.Add(new ProductCategory { Name = categoryName }).Entity;

            var unit = await _context.ProductUnits.FirstOrDefaultAsync(u => u.Name == unitName)
                       ?? _context.ProductUnits.Add(new ProductUnit { Name = unitName }).Entity;

            var description = string.IsNullOrWhiteSpace(NewProduct.Description)
                ? ProductDescriptionTemplates.DefaultForCategory(categoryName, NewProduct.Name)
                : NewProduct.Description.Trim();

            _context.Products.Add(new Product
            {
                Name = NewProduct.Name.Trim(),
                Description = description,
                Price = NewProduct.Price,
                Quantity = NewProduct.Quantity,
                ImageUrl = NewProduct.ImageUrl,
                Farmer = farmer,
                CategoryRef = category,
                UnitRef = unit
            });

            await _context.SaveChangesAsync();
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return RedirectToPage();

            try
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["Ok"] = $"Товар «{product.Name}» видалено.";
            }
            catch (DbUpdateException)
            {
                // Є позиції замовлень з цим товаром (зовнішній ключ RESTRICT) — історію продажів видаляти не можна.
                TempData["Error"] = $"Товар «{product.Name}» є в замовленнях, тому його не можна видалити. Встановіть кількість 0 — і він зникне з вітрини.";
            }
            return RedirectToPage();
        }

        private async Task LoadProductsAsync()
        {
            Products = await _context.Products
                .Include(p => p.Farmer).Include(p => p.CategoryRef).Include(p => p.UnitRef)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }
    }

    /// <summary>Поля форми «Додати товар» (імена полів у розмітці: NewProduct.*).</summary>
    public class ProductInput
    {
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(0.01, 1000000)]
        public decimal Price { get; set; }

        [Range(0, 1000000)]
        public decimal Quantity { get; set; }

        [Required, StringLength(100)]
        public string FarmerName { get; set; } = string.Empty;

        public string? Category { get; set; }
        public string? Unit { get; set; }
        public string? ImageUrl { get; set; }
    }
}
