using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BestGuest.Pages
{
    public class LoginModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public LoginModel(IConfiguration config, IWebHostEnvironment env)
        {
            _config = config;
            _env = env;
        }

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            // Пароль береться з налаштувань (Admin:Password). Без налаштування вхід можливий лише в Development.
            var secret = _config["Admin:Password"];
            if (string.IsNullOrWhiteSpace(secret))
                secret = _env.IsDevelopment() ? "Admin123" : null;

            if (secret != null && FixedTimeEquals(Password ?? "", secret))
            {
                var claims = new List<Claim> { new Claim(ClaimTypes.Name, "Farmer") };
                var identity = new ClaimsIdentity(claims, "Cookies");
                await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(identity));
                return RedirectToPage("/OrdersAdmin");
            }

            ErrorMessage = "Невірний пароль. Спробуйте ще раз.";
            return Page();
        }

        private static bool FixedTimeEquals(string a, string b)
            => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
    }
}
