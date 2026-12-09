using Application_Common;
using Application_Core.Security;
using Microsoft.Extensions.DependencyInjection;

namespace Application_Infrastructure.Security
{
    public static class AuthorizationExtensions
    {
        /// <summary>Role-claim policies. Role names come from AppSettings:Authorization (defaults PlatformAdmin / Admin).</summary>
        public static IServiceCollection AddAppAuthorization(this IServiceCollection services, AuthorizationSetting? setting = null)
        {
            AuthorizationSetting s = setting ?? APISetting.Authorization;
            services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthPolicies.PlatformAdmin, p => p.RequireAuthenticatedUser().RequireRole(s.PlatformAdminRole));
                options.AddPolicy(AuthPolicies.OrgAdmin, p => p.RequireAuthenticatedUser().RequireRole(s.OrgAdminRole, s.PlatformAdminRole));
            });
            return services;
        }
    }
}
