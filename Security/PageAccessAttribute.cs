using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace SRVIndia.Security
{
    /// <summary>
    /// Requires a signed-in, active admin user. With a page key, also requires that the user
    /// has the right to that page (SuperAdmin always passes).
    /// Usage: [PageAccess], [PageAccess(AdminPages.Enquiries)] (view),
    /// or [PageAccess(AdminPages.Products, edit: true)] for actions that add, change or delete.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class PageAccessAttribute : TypeFilterAttribute
    {
        public PageAccessAttribute(string? pageKey = null, bool edit = false) : base(typeof(PageAccessFilter))
        {
            Arguments = new object[] { pageKey ?? string.Empty, edit };
        }
    }

    public class PageAccessFilter : IAsyncAuthorizationFilter
    {
        private readonly string _pageKey;
        private readonly bool _edit;
        private readonly IPermissionService _permissions;

        public PageAccessFilter(string pageKey, bool edit, IPermissionService permissions)
        {
            _pageKey = pageKey;
            _edit = edit;
            _permissions = permissions;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            // A method-level [PageAccess] overrides the controller-level one.
            var nearest = context.Filters.OfType<PageAccessFilter>().LastOrDefault();
            if (nearest != null && !ReferenceEquals(nearest, this)) return;

            var http = context.HttpContext;

            if (http.User.Identity?.IsAuthenticated != true)
            {
                context.Result = new ChallengeResult(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var user = await _permissions.GetCurrentUserAsync();
            if (user == null)
            {
                // Account was deleted or deactivated after sign-in: end the session.
                await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl = http.Request.Path + http.Request.QueryString });
                return;
            }

            if (string.IsNullOrEmpty(_pageKey)) return;

            var allowed = _edit
                ? await _permissions.CanEditAsync(_pageKey)
                : await _permissions.HasAccessAsync(_pageKey);

            if (allowed) return;

            if (_edit && await _permissions.HasAccessAsync(_pageKey))
            {
                // Read-only user tried to change something: send them back with a message.
                if (http.RequestServices.GetService(typeof(ITempDataDictionaryFactory)) is ITempDataDictionaryFactory tdf)
                {
                    tdf.GetTempData(http)["Error"] = "You have read-only access to this page. Ask a SuperAdmin for Add/Edit rights.";
                }
                var page = AdminPages.All.FirstOrDefault(p => p.Key == _pageKey);
                context.Result = page != null
                    ? new RedirectToActionResult(page.Action, page.Controller, null)
                    : new RedirectToActionResult("AccessDenied", "Account", null);
                return;
            }

            context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
        }
    }
}
