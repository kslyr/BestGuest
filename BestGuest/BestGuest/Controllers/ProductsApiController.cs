using Microsoft.AspNetCore.Mvc;
using BestGuest.Data; // Підключаємо доступ до нашої бази даних
using BestGuest.Models; // Підключаємо опис моделі продукту

namespace BestGuest.Controllers
{
    // Вказуємо шлях до цього API. [controller] автоматично заміниться на "ProductsApi"
    // Тобто адреса буде: https://localhost:XXXX/api/productsapi
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        // Конструктор: кажемо контролеру використовувати нашу базу даних
        public ProductsApiController(AppDbContext context)
        {
            _context = context;
        }

        // Це метод GET. Він спрацьовує, коли JavaScript у каталозі каже: "Дай мені товари!"
        [HttpGet]
        public IActionResult GetProducts()
        {
            // 1. Ідемо в базу даних і беремо список усіх товарів
            var products = _context.Products.ToList();

            // 2. Віддаємо цей список у форматі JSON (це такий текстовий формат, який розуміє браузер)
            // Повертаємо статус "Ok" (200), що означає - все пройшло успішно
            return Ok(products);
        }
    }
}
