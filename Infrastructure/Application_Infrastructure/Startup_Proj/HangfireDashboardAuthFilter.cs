using Hangfire.Dashboard;
using Microsoft.AspNetCore.Http;
using System.Net;

namespace Application_Infrastructure.Startup_Proj
{
    /// <summary>
    /// Hangfire dashboard access: an authenticated user, or a direct (non-proxied) loopback call.
    /// Everyone else is denied.
    /// </summary>
    public class HangfireDashboardAuthFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) => IsAllowed(context.GetHttpContext());

        public static bool IsAllowed(HttpContext httpContext)
        {
            if (httpContext.User?.Identity?.IsAuthenticated == true)
            {
                return true;
            }

            IPAddress? remote = httpContext.Connection.RemoteIpAddress;
            bool proxied = httpContext.Request.Headers.ContainsKey("X-Forwarded-For") || httpContext.Request.Headers.ContainsKey("Forwarded");
            return remote != null && IPAddress.IsLoopback(remote) && !proxied;
        }
    }
}
