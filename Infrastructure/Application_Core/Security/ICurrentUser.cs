namespace Application_Core.Security
{
    /// <summary>Claim names written by the login API and read back by every other API.</summary>
    public static class AppClaims
    {
        public const string UserId = "uid";
        public const string OrgProdId = "orgProdId";
    }

    public static class AuthPolicies
    {
        /// <summary>Platform operator: org signup, Hangfire dashboard.</summary>
        public const string PlatformAdmin = "PlatformAdmin";

        /// <summary>Tenant admin (platform admin also passes): create, update, delete inside the caller's own org.</summary>
        public const string OrgAdmin = "OrgAdmin";
    }

    /// <summary>Caller identity taken from the validated token. Handlers must use this, never ids from the request body.</summary>
    public interface ICurrentUser
    {
        /// <summary>Throws <see cref="UnauthorizedAccessException"/> when the token has no user claim.</summary>
        int UserId { get; }

        /// <summary>Throws <see cref="UnauthorizedAccessException"/> when the token has no org claim.</summary>
        int OrgProdId { get; }
    }
}
