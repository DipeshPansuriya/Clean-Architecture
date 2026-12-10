using Application_Core.Security;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Application_Infrastructure.Security
{
    public class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor accessor;

        public CurrentUser(IHttpContextAccessor accessor)
        {
            this.accessor = accessor;
        }

        public int UserId => Read(AppClaims.UserId);

        public int OrgProdId => Read(AppClaims.OrgProdId);

        private int Read(string claimType)
        {
            ClaimsPrincipal? user = accessor.HttpContext?.User;
            string? value = user?.FindFirst(claimType)?.Value;
            if (user?.Identity?.IsAuthenticated != true || !int.TryParse(value, out int id) || id <= 0)
            {
                throw new UnauthorizedAccessException("Token has no " + claimType + " claim");
            }
            return id;
        }
    }
}
