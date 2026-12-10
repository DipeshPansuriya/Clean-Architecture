namespace Application_Common
{
    public class APISetting
    {
        public static string UserDBConnection { get; set; }
        public static string MasterDBConnection { get; set; }
        public static string LogDBConnection { get; set; }
        public static string HangfireDBConnection { get; set; }
        public static string Secret { get; set; }
        public static string CORSAllowOrigin { get; set; }
        public static EmailConfiguration EmailConfiguration { get; set; }
        public static ErrorEmail ErrorEmail { get; set; }
        public static CacheSetting CacheConfiguration { get; set; }
        public static string XMLFilePath { get; set; }
        public static Jwt Jwt { get; set; }
        public static AuthorizationSetting Authorization { get; set; } = new AuthorizationSetting();
        public static CryptoSetting Crypto { get; set; } = new CryptoSetting();
    }

    public class Jwt
    {
        public string Key { get; set; }
        public string Issuer { get; set; }
        public string Audience { get; set; }

        /// <summary>Audience used for signing and validation. Distinct from the issuer unless configured.</summary>
        public string EffectiveAudience => string.IsNullOrWhiteSpace(Audience) ? Issuer + "-api" : Audience;
    }

    public class AuthorizationSetting
    {
        public string PlatformAdminRole { get; set; } = "PlatformAdmin";
        public string OrgAdminRole { get; set; } = "Admin";
    }

    /// <summary>
    /// Values come from the environment (AppSettings__Crypto__*), never from code or appsettings.json.
    /// IV falls back to Key because the legacy data was encrypted with Key == IV.
    /// </summary>
    public class CryptoSetting
    {
        public string Key { get; set; }
        public string IV { get; set; }
        public string DefaultKey { get; set; }
        public string DefaultIV { get; set; }
        public string TosUserId { get; set; }
        public string TosPassword { get; set; }
    }

    public class EmailConfiguration
    {
        public string SMTPAddress { get; set; }
        public int Port { get; set; }
        public bool SSL { get; set; }
        public string UserId { get; set; }
        public string Password { get; set; }
        public string SMTPSecure { get; set; }
    }

    public class ErrorEmail
    {
        public string SMTPAddress { get; set; }
        public int Port { get; set; }
        public bool SSL { get; set; }
        public string UserId { get; set; }
        public string Password { get; set; }
        public string FromEmail { get; set; }
        public string CCEmail { get; set; }
        public string SMTPSecure { get; set; }
    }

    public class CacheSetting
    {
        public string EnableCache { get; set; }
        public string CacheURL { get; set; }
        public double AbsoluteExpirationInHours { get; set; }
        public double SlidingExpirationInMinutes { get; set; }
    }
}