using Application_Common;
using Application_Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Application_Infrastructure
{
    public static class JWTAddExtension
    {
        public static void AddJwtAuthentication(this IServiceCollection services,
            IConfigurationBuilder builder)
        {
            services.AddAppAuthorization();
            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = BuildValidationParameters(APISetting.Jwt);
                });
        }

        /// <summary>Strict validation: signature, issuer, a distinct audience, lifetime (1 min skew), HS256 only.</summary>
        public static TokenValidationParameters BuildValidationParameters(Jwt jwt)
        {
            return new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ClockSkew = TimeSpan.FromMinutes(1),
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.EffectiveAudience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            };
        }
    }
}