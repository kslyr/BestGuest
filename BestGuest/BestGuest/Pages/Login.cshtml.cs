using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace BestGuest.Pages
{
    public class LoginModel : PageModel
    {
        [BindProperty]
        public string Password { get; set; }
        public string ErrorMessage { get; set; }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            //Пароль для фермера
            string secretPassword = "Admin123";

            if (Password == secretPassword)
            {
                // Створюємо "посвідчення" для браузера, що ми — фермер
                var claims = new List<Claim> { new Claim(ClaimTypes.Name, "Farmer") };
                // Створюємо "посвідчення особи" на основі цих прав
                var identity = new ClaimsIdentity(claims, "Cookies");
                var principal = new ClaimsPrincipal(identity);

                // "Залогинюємо" користувача
                await HttpContext.SignInAsync("Cookies", principal);

                return RedirectToPage("/OrdersAdmin");
            }
            // Якщо пароль невірний — показуємо помилку
            ErrorMessage = "Невірний пароль! Спробуйте ще раз.";
            return Page();
        }
    }
}