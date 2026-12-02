using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            // �������� �� ����������, �������� ��������
            Orders = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.StatusRef)
                .Include(o => o.OrderItems).ThenInclude(i => i.Product).ThenInclude(p => p!.UnitRef)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
        }
    
        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order != null)
            {
                // Позиції та історія статусів видаляються каскадно (ON DELETE CASCADE).
                _context.Orders.Remove(order);
                await _context.SaveChangesAsync();
            }
            return RedirectToPage();
        }
    }
}
