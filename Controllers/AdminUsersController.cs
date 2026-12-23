using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SRVIndia.Models;
using SRVIndia.Security;

namespace SRVIndia.Controllers
{
    /// <summary>Create admin users and assign each page's access (Read only or Add/Edit). SuperAdmin only.</summary>
    [PageAccess(AdminPages.Users)]
    public class AdminUsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<AdminUser> _hasher = new();

        public AdminUsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index()
        {
            var users = await _context.AdminUsers
                .AsNoTracking()
                .Include(u => u.Permissions)
                .OrderBy(u => u.Username)
                .ToListAsync();
            return View(users);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View("Form", new AdminUserFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Password is required.");

            await ValidateCommonAsync(model);
            if (!ModelState.IsValid) return View("Form", model);

            var user = new AdminUser
            {
                FullName = model.FullName.Trim(),
                Username = model.Username.Trim(),
                Email = model.Email?.Trim(),
                Role = model.Role,
                IsActive = model.IsActive,
                CreatedAt = DateTime.Now
            };
            user.PasswordHash = _hasher.HashPassword(user, model.Password!);
            ApplyPermissions(user, model);

            _context.AdminUsers.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.AdminUsers.Include(u => u.Permissions).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            return View("Form", new AdminUserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                PageLevels = user.Permissions.ToDictionary(p => p.PageKey, p => p.AccessLevel)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminUserFormViewModel model)
        {
            model.Id = id;
            var user = await _context.AdminUsers.Include(u => u.Permissions).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            await ValidateCommonAsync(model);

            if (id == CurrentUserId && (!model.IsActive || model.Role != AdminRoles.SuperAdmin))
                ModelState.AddModelError(string.Empty, "You cannot deactivate yourself or remove your own SuperAdmin role.");

            if (user.IsSuperAdmin && (model.Role != AdminRoles.SuperAdmin || !model.IsActive) && !await HasAnotherActiveSuperAdminAsync(id))
                ModelState.AddModelError(string.Empty, "At least one active SuperAdmin must remain.");

            if (!ModelState.IsValid) return View("Form", model);

            user.FullName = model.FullName.Trim();
            user.Username = model.Username.Trim();
            user.Email = model.Email?.Trim();
            user.Role = model.Role;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                user.PasswordHash = _hasher.HashPassword(user, model.Password);
                user.FailedLoginCount = 0;
                user.LockoutEndUtc = null;
            }

            _context.UserPermissions.RemoveRange(user.Permissions);
            user.Permissions.Clear();
            ApplyPermissions(user, model);

            await _context.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound();

            if (id == CurrentUserId)
                TempData["Error"] = "You cannot deactivate your own account.";
            else if (user.IsActive && user.IsSuperAdmin && !await HasAnotherActiveSuperAdminAsync(id))
                TempData["Error"] = "At least one active SuperAdmin must remain.";
            else
            {
                user.IsActive = !user.IsActive;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"User '{user.Username}' {(user.IsActive ? "activated" : "deactivated")}.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound();

            if (id == CurrentUserId)
                TempData["Error"] = "You cannot delete your own account.";
            else if (user.IsSuperAdmin && !await HasAnotherActiveSuperAdminAsync(id))
                TempData["Error"] = "At least one active SuperAdmin must remain.";
            else
            {
                _context.AdminUsers.Remove(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"User '{user.Username}' deleted.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateCommonAsync(AdminUserFormViewModel model)
        {
            if (!AdminRoles.All.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Invalid role.");

            var username = model.Username?.Trim() ?? string.Empty;
            if (await _context.AdminUsers.AnyAsync(u => u.Username == username && u.Id != (model.Id ?? 0)))
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");

            if (model.Role == AdminRoles.Admin && model.IsActive && !AdminPages.Grantable.Any(p => model.LevelFor(p.Key) != AccessLevels.None))
                ModelState.AddModelError(nameof(model.PageLevels), "Give this user Read only or Add/Edit access to at least one page.");
        }

        private static void ApplyPermissions(AdminUser user, AdminUserFormViewModel model)
        {
            // SuperAdmins have every right implicitly; store rights only for regular admins.
            if (model.Role == AdminRoles.SuperAdmin) return;

            foreach (var page in AdminPages.Grantable)
            {
                var level = model.LevelFor(page.Key);
                if (level != AccessLevels.None)
                    user.Permissions.Add(new UserPermission { PageKey = page.Key, AccessLevel = level });
            }
        }

        private Task<bool> HasAnotherActiveSuperAdminAsync(int excludingId) =>
            _context.AdminUsers.AnyAsync(u => u.Id != excludingId && u.IsActive && u.Role == AdminRoles.SuperAdmin);
    }
}
