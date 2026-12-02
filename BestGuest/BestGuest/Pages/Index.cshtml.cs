using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BestGuest.Models;
using BestGuest.Data;

namespace BestGuest.Pages
{
    public class IndexModel : PageModel
    {
        public static string AllCategories => ProductCategories.All;

        private readonly AppDbContext _context;

        public IndexModel(AppDbContext context)
        {
            _context = context;
        }

        public IList<Product> Products { get; set; } = default!;

        [BindProperty(SupportsGet = true)]
        public string? CurrentCategory { get; set; }

        public async Task OnGetAsync()
        {
            if (_context.Products == null)
                return;

            var all = await _context.Products
                .Include(p => p.Farmer).Include(p => p.CategoryRef).Include(p => p.UnitRef)
                .Where(p => p.Quantity > 0).ToListAsync();

            if (string.IsNullOrEmpty(CurrentCategory) || CurrentCategory == AllCategories)
            {
                Products = all;
                return;
            }

            Products = all
                .Where(p => ProductCategories.Resolve(p.Category, p.Name) == CurrentCategory)
                .ToList();
        }

        public IActionResult OnPostAddToCart(int id)
        {
            return RedirectToPage(new { CurrentCategory });
        }
    }
}
