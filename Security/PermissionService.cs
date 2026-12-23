using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SRVIndia.Models;

namespace SRVIndia.Security
{
    public interface IPermissionService
    {
        /// <summary>The signed-in admin user (null if not signed in, deleted or deactivated). Cached per request.</summary>
        Task<AdminUser?> GetCurrentUserAsync();

        /// <summary>Can open (view) the page: Read or Edit level.</summary>
        Task<bool> HasAccessAsync(string pageKey);

        /// <summary>Can add, edit, hide or delete on the page: Edit level (SuperAdmin always).</summary>
        Task<bool> CanEditAsync(string pageKey);

        Task<IReadOnlyList<AdminPage>> GetAllowedPagesAsync();
    }

    /// <summary>
    /// Reads rights from the database on every request (cached for the request only),
    /// so changes to a user's rights or active status take effect immediately.
    /// </summary>
    public class PermissionService : IPermissionService
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpContextAccessor _http;

        private bool _loaded;
        private AdminUser? _user;

        public PermissionService(ApplicationDbContext db, IHttpContextAccessor http)
        {
            _db = db;
            _http = http;
        }

        public async Task<AdminUser?> GetCurrentUserAsync()
        {
            if (_loaded) return _user;
            _loaded = true;

            var principal = _http.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true) return null;

            if (!int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return null;

            _user = await _db.AdminUsers
                .AsNoTracking()
                .Include(u => u.Permissions)
                .FirstOrDefaultAsync(u => u.Id == id && u.IsActive);

            return _user;
        }

        public async Task<bool> HasAccessAsync(string pageKey)
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return false;
            if (user.IsSuperAdmin) return true;
            if (pageKey == AdminPages.Users) return false; // SuperAdmin-only
            return user.Permissions.Any(p => p.PageKey == pageKey);
        }

        public async Task<bool> CanEditAsync(string pageKey)
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return false;
            if (user.IsSuperAdmin) return true;
            if (pageKey == AdminPages.Users) return false; // SuperAdmin-only
            return user.Permissions.Any(p => p.PageKey == pageKey && p.AccessLevel == AccessLevels.Edit);
        }

        public async Task<IReadOnlyList<AdminPage>> GetAllowedPagesAsync()
        {
            var result = new List<AdminPage>();
            foreach (var page in AdminPages.All)
            {
                if (await HasAccessAsync(page.Key)) result.Add(page);
            }
            return result;
        }
    }
}
