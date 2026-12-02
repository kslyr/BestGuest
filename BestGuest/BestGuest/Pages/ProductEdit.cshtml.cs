using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BestGuest.Data;

namespace BestGuest.Pages
{
    [Authorize]
    public class ProductEditModel : PageModel
    {
        private readonly AppDbContext _context;

        public ProductEditModel(AppDbContext context)
        {
            _context = context;
        }

        [BindProperty]
        public ProductEditInput Input { get; set; } = new();

        public List<SelectListItem> Farmers { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Units { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var p = await _context.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (p == null)
                return RedirectToPage("/Products");

            Input = new ProductEditInput
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Quantity = p.Quantity,
                ImageUrl = p.ImageUrl,
                FarmerId = p.FarmerId,
                CategoryId = p.CategoryId,
                UnitId = p.UnitId
            };
            await LoadListsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return Page();
            }

            var p = await _context.Products.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null)
                return RedirectToPage("/Products");

            p.Name = Input.Name.Trim();
            p.Description = Input.Description?.Trim() ?? string.Empty;
            p.Price = Input.Price;
            p.Quantity = Input.Quantity;
            p.ImageUrl = string.IsNullOrWhiteSpace(Input.ImageUrl) ? null : Input.ImageUrl.Trim();
            p.FarmerId = Input.FarmerId;
            p.CategoryId = Input.CategoryId;
            p.UnitId = Input.UnitId;

            await _context.SaveChangesAsync();
            TempData["Ok"] = $"Товар «{p.Name}» збережено.";
            return RedirectToPage("/Products");
        }

        private async Task LoadListsAsync()
        {
            Farmers = await _context.Farmers.OrderBy(f => f.Name)
                .Select(f => new SelectListItem(f.Name, f.Id.ToString())).ToListAsync();
            Categories = await _context.ProductCategories.OrderBy(c => c.Name)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();
            Units = await _context.ProductUnits.OrderBy(u => u.Name)
                .Select(u => new SelectListItem(u.Name, u.Id.ToString())).ToListAsync();
        }
    }

    public class ProductEditInput
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Range(0.01, 1000000)]
        public decimal Price { get; set; }

        [Range(0, 1000000)]
        public decimal Quantity { get; set; }

        [StringLength(500)]
        public string? ImageUrl { get; set; }

        public int FarmerId { get; set; }
        public int? CategoryId { get; set; }
        public int? UnitId { get; set; }
    }
}
