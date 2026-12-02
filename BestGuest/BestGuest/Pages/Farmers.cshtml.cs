using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BestGuest.Data;

namespace BestGuest.Pages
{
    [Authorize]
    public class FarmersModel : PageModel
    {
        private readonly AppDbContext _context;

        public FarmersModel(AppDbContext context)
        {
            _context = context;
        }

        public List<FarmerRow> Rows { get; set; } = new();

        [BindProperty]
        public FarmerInput Input { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public int? EditId { get; set; }

        public async Task OnGetAsync()
        {
            if (EditId.HasValue)
            {
                var f = await _context.Farmers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == EditId.Value);
                if (f != null)
                    Input = new FarmerInput { Id = f.Id, Name = f.Name, Phone = f.Phone, Region = f.Region, IsActive = f.IsActive };
            }
            await LoadAsync();
        }

        public async Task<IActionResult> OnPostSaveAsync()
        {
            Input.Name = (Input.Name ?? "").Trim();

            if (await _context.Farmers.AnyAsync(f => f.Name == Input.Name && f.Id != Input.Id))
                ModelState.AddModelError("Input.Name", "Фермер з таким ім'ям уже існує.");

            if (!ModelState.IsValid)
            {
                EditId = Input.Id > 0 ? Input.Id : null;
                await LoadAsync();
                return Page();
            }

            Farmer? farmer;
            if (Input.Id > 0)
            {
                farmer = await _context.Farmers.FirstOrDefaultAsync(f => f.Id == Input.Id);
                if (farmer == null)
                    return RedirectToPage();
            }
            else
            {
                farmer = new Farmer();
                _context.Farmers.Add(farmer);
            }

            farmer.Name = Input.Name;
            farmer.Phone = string.IsNullOrWhiteSpace(Input.Phone) ? null : Input.Phone.Trim();
            farmer.Region = string.IsNullOrWhiteSpace(Input.Region) ? null : Input.Region.Trim();
            farmer.IsActive = Input.IsActive;

            await _context.SaveChangesAsync();
            TempData["Ok"] = $"Фермера «{farmer.Name}» збережено.";
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var farmer = await _context.Farmers.FirstOrDefaultAsync(f => f.Id == id);
            if (farmer == null)
                return RedirectToPage();

            try
            {
                _context.Farmers.Remove(farmer);
                await _context.SaveChangesAsync();
                TempData["Ok"] = $"Фермера «{farmer.Name}» видалено.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"У фермера «{farmer.Name}» є товари — спочатку видаліть або перенесіть їх.";
            }
            return RedirectToPage();
        }

        private async Task LoadAsync()
        {
            Rows = await _context.Farmers
                .AsNoTracking()
                .OrderBy(f => f.Name)
                .Select(f => new FarmerRow
                {
                    Id = f.Id,
                    Name = f.Name,
                    Phone = f.Phone,
                    Region = f.Region,
                    IsActive = f.IsActive,
                    ProductsCount = f.Products.Count
                })
                .ToListAsync();
        }
    }

    public class FarmerRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Region { get; set; }
        public bool IsActive { get; set; }
        public int ProductsCount { get; set; }
    }

    public class FarmerInput
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Вкажіть ім'я"), StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(100)]
        public string? Region { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
