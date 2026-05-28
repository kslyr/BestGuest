using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BestGuest.Data;

namespace BestGuest.Pages
{
    [Authorize]
    public class OrdersAdminModel : PageModel
    {
        private readonly AppDbContext _context;

        public OrdersAdminModel(AppDbContext context)
        {
            _context = context;
        }

        public List<Order> Orders { get; set; } = new();

        public async Task OnGetAsync()
        {
            // Отримуємо всі замовлення, спочатку найновіші
            Orders = await _context.Orders
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }
    }
}
