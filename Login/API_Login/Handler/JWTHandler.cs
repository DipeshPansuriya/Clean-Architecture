using Application_Common;
using Application_Core.Security;
using Login_Command.Model;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace API_Login.Handler
{
    public class JWTHandler
    {
        private readonly Jwt jwt;

        public JWTHandler() : this(APISetting.Jwt)
        {
        }

        public JWTHandler(Jwt jwt)
        {
            this.jwt = jwt;
        }

        /// <summary>Issues a token whose claims carry the user, the tenant and the roles. Other APIs trust only these claims.</summary>
        public string GenerateJSONWebToken(UserInfo user)
        {
            SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
            SigningCredentials signCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            List<Claim> claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(AppClaims.UserId, user.UserId.ToString()),
                new Claim(AppClaims.OrgProdId, user.OrgProdId.ToString()),
            };
            foreach (string role in (user.ParentMenu ?? Enumerable.Empty<UserRightDtl>())
                .Select(m => m.RoleName)
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                claims.Add(new Claim("role", role)); // short name; the bearer handler maps it back to ClaimTypes.Role
            }

            JwtSecurityToken token = new JwtSecurityToken(
                issuer: jwt.Issuer,
                audience: jwt.EffectiveAudience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(60),
                signingCredentials: signCredentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
