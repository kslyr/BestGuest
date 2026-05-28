using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using BestGuest;
using BestGuest.Models;
using BestGuest.Data;
using Microsoft.AspNetCore.Authorization;

namespace BestGuest.Pages
{
    [Authorize] // ˜˜˜˜˜˜˜˜˜ ˜˜˜˜ ˜˜ ˜˜˜˜˜˜˜ ˜˜˜ ˜˜˜˜˜˜
    public class ProductsModel : PageModel
    {
        private readonly AppDbContext _context;

        //?˜˜˜˜˜˜˜˜ ˜˜˜˜ ˜˜˜˜˜ ˜˜ ˜˜˜˜˜˜˜
        public ProductsModel(AppDbContext context)
        {
            _context = context;
        }

        public List<Product> Products { get; set; } = new List<Product>();

        [BindProperty]
        public Product NewProduct { get; set; }

        // ˜˜˜˜˜ ˜˜˜˜˜˜˜˜˜ ˜˜˜ ˜˜˜˜˜˜˜˜˜˜˜˜ ˜˜˜˜˜˜˜: ˜˜˜˜˜˜ ˜˜ ˜˜˜˜˜˜ ˜ ˜˜˜˜
        public void OnGet()
        {
            Products = _context.Products.ToList();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (string.IsNullOrWhiteSpace(NewProduct.Unit))
                NewProduct.Unit = ProductUnits.Resolve(NewProduct.Category, NewProduct.Name);

            if (string.IsNullOrWhiteSpace(NewProduct.Description))
                NewProduct.Description = ProductDescriptionTemplates.DefaultForCategory(NewProduct.Category, NewProduct.Name);

            _context.Products.Add(NewProduct);
            _context.SaveChanges();

            // ˜˜˜˜˜˜˜˜˜˜˜˜˜˜˜ ˜˜˜˜˜˜˜, ˜˜˜ ˜˜˜˜˜˜˜˜ ˜˜˜˜˜˜˜˜˜ ˜˜˜˜˜˜
            return RedirectToPage();
        }
    }
}
