using Hangfire.Dashboard;
using Microsoft.AspNetCore.Http;
using Application_Common;

namespace Application_Infrastructure.Startup_Proj
{
    /// <summary>
    /// Hangfire dashboard access: only a caller whose token carries the platform admin role.
    /// No loopback exception (a same-host reverse proxy makes every request look local).
    /// </summary>
    public class HangfireDashboardAuthFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) => IsAllowed(context.GetHttpContext());

        public static bool IsAllowed(HttpContext httpContext)
        {
            return httpContext.User?.Identity?.IsAuthenticated == true
                && httpContext.User.IsInRole(APISetting.Authorization.PlatformAdminRole);
        }
    }
}
