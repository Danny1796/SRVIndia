using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SRVIndia.Models;
using SRVIndia.Security;

namespace SRVIndia.Controllers
{
    public class AccountController : Controller
    {
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<AdminUser> _hasher = new();

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Dashboard", "Admin");

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var username = model.Username.Trim();
            var user = await _context.AdminUsers.FirstOrDefaultAsync(u => u.Username == username);

            if (user != null && user.LockoutEndUtc.HasValue && user.LockoutEndUtc > DateTime.UtcNow)
            {
                ModelState.AddModelError(string.Empty, "Account is locked because of too many failed attempts. Try again later.");
                return View(model);
            }

            var verified = user != null
                && _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password) != PasswordVerificationResult.Failed;

            if (user == null || !verified)
            {
                if (user != null)
                {
                    user.FailedLoginCount++;
                    if (user.FailedLoginCount >= MaxFailedAttempts)
                    {
                        user.LockoutEndUtc = DateTime.UtcNow.Add(LockoutDuration);
                        user.FailedLoginCount = 0;
                    }
                    await _context.SaveChangesAsync();
                }
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Your account is disabled. Please contact the administrator.");
                return View(model);
            }

            user.FailedLoginCount = 0;
            user.LockoutEndUtc = null;
            user.LastLoginAt = DateTime.Now;
            await _context.SaveChangesAsync();

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new("FullName", user.FullName),
                new(ClaimTypes.Role, user.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = model.RememberMe });

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);

            return RedirectToAction("Dashboard", "Admin");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [PageAccess]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [PageAccess]
        [HttpGet]
        public IActionResult ChangePassword() => View();

        [PageAccess]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return RedirectToAction(nameof(Login));

            if (string.IsNullOrEmpty(currentPassword)
                || _hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
                ModelState.AddModelError(string.Empty, "Current password is incorrect.");
            else if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 8)
                ModelState.AddModelError(string.Empty, "New password must be at least 8 characters.");
            else if (newPassword != confirmPassword)
                ModelState.AddModelError(string.Empty, "New passwords do not match.");

            if (!ModelState.IsValid) return View();

            user.PasswordHash = _hasher.HashPassword(user, newPassword);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Your password has been changed.";
            return RedirectToAction("Dashboard", "Admin");
        }
    }
}
