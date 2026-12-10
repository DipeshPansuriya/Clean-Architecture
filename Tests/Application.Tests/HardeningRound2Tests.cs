using API_Login.Handler;
using Application_Common;
using Application_Core;
using Application_Core.Security;
using Application_Infrastructure;
using Application_Infrastructure.Startup_Proj;
using Login_Command.List;
using Login_Command.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using User_Command.AdminOrg.InsertUpdate;
using User_Command.AdminUser.InsertUpdate;
using Xunit;

namespace Application.Tests
{
    [Collection("Statics")]
    public class HardeningRound2Tests
    {
        private static readonly Jwt TestJwt = new Jwt { Key = new string('k', 40), Issuer = "iss", Audience = "aud" };

        private static string Token(Jwt jwt, string alg = SecurityAlgorithms.HmacSha256, string? audience = null, string? key = null)
        {
            SigningCredentials creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key ?? jwt.Key)), alg);
            JwtSecurityToken t = new JwtSecurityToken(jwt.Issuer, audience ?? jwt.EffectiveAudience,
                new[] { new Claim(AppClaims.OrgProdId, "5"), new Claim("role", "Admin") }, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(5), creds);
            return new JwtSecurityTokenHandler().WriteToken(t);
        }

        private static ClaimsPrincipal Validate(string token, Jwt? jwt = null)
        {
            return new JwtSecurityTokenHandler().ValidateToken(token, JWTAddExtension.BuildValidationParameters(jwt ?? TestJwt), out _);
        }

        // ---- JWT hardening
        [Fact]
        public void Jwt_LoginToken_ValidatesWithApiSettings_AndMapsRole()
        {
            string token = new JWTHandler(TestJwt).GenerateJSONWebToken(new UserInfo { UserId = 1, OrgProdId = 5, ParentMenu = new List<UserRightDtl> { new UserRightDtl { RoleName = "Admin" } } });
            ClaimsPrincipal p = Validate(token);
            Assert.True(p.IsInRole("Admin"));
            Assert.Equal("5", p.FindFirst(AppClaims.OrgProdId)!.Value);
        }

        [Fact]
        public void Jwt_AudienceEqualToIssuer_IsRejected() =>
            Assert.ThrowsAny<SecurityTokenException>(() => Validate(Token(TestJwt, audience: "iss")));

        [Fact]
        public void Jwt_OtherAlgorithm_IsRejected()
        {
            Jwt longKey = new Jwt { Key = new string('k', 80), Issuer = "iss", Audience = "aud" }; // HS512 needs a 64-byte key; same key, different algorithm
            Assert.ThrowsAny<SecurityTokenException>(() => Validate(Token(longKey, alg: SecurityAlgorithms.HmacSha512), longKey));
            Validate(Token(longKey), longKey); // control: HS256 with the same key passes
        }

        [Fact]
        public void Jwt_WrongKey_IsRejected() =>
            Assert.ThrowsAny<SecurityTokenException>(() => Validate(Token(TestJwt, key: new string('x', 40))));

        [Fact]
        public void Jwt_DefaultAudience_DiffersFromIssuer()
        {
            Jwt j = new Jwt { Key = "k", Issuer = "iss" };
            Assert.NotEqual(j.Issuer, j.EffectiveAudience);
        }

        [Fact]
        public void RequireSecrets_RejectsShortJwtKey_WithoutPrintingIt()
        {
            Dictionary<string, string?> cfg = new Dictionary<string, string?>
            {
                ["AppSettings:UserDBConnection"] = "u", ["AppSettings:MasterDBConnection"] = "m", ["AppSettings:LogDBConnection"] = "l",
                ["AppSettings:HangfireDBConnection"] = "h", ["AppSettings:EmailConfiguration:Password"] = "p",
                ["AppSettings:Jwt:Key"] = "short-secret-xyz",
            };
            IConfiguration c = new ConfigurationBuilder().AddInMemoryCollection(cfg).Build();
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => StartupProj.RequireSecrets(c));
            Assert.Contains("AppSettings__Jwt__Key", ex.Message);
            Assert.DoesNotContain("short-secret-xyz", ex.Message);

            cfg["AppSettings:Jwt:Key"] = new string('k', 32);
            StartupProj.RequireSecrets(new ConfigurationBuilder().AddInMemoryCollection(cfg).Build());
        }

        // ---- CORS
        [Fact]
        public void Cors_EmptyConfig_ProductionAllowsNoOrigin()
        {
            (bool any, string[] origins) = StartupProj.ResolveCorsOrigins("", isDevelopment: false);
            Assert.False(any);
            Assert.Empty(origins);
        }

        [Fact]
        public void Cors_EmptyConfig_DevelopmentAllowsAny() =>
            Assert.True(StartupProj.ResolveCorsOrigins(null, isDevelopment: true).AllowAny);

        [Fact]
        public void Cors_CommaList_IsSplitAndTrimmed_AndStarIsNotAnyInProduction()
        {
            (bool any, string[] origins) = StartupProj.ResolveCorsOrigins(" https://a.example.com , https://b.example.com,", isDevelopment: false);
            Assert.False(any);
            Assert.Equal(new[] { "https://a.example.com", "https://b.example.com" }, origins);

            (bool any2, string[] o2) = StartupProj.ResolveCorsOrigins("*", isDevelopment: false);
            Assert.False(any2);
            Assert.Empty(o2);
        }

        // ---- Hangfire
        [Fact]
        public void Hangfire_RequiresPlatformAdminRole()
        {
            DefaultHttpContext ok = new DefaultHttpContext { User = Principals.With("PlatformAdmin") };
            Assert.True(HangfireDashboardAuthFilter.IsAllowed(ok));

            DefaultHttpContext plain = new DefaultHttpContext { User = Principals.With("Admin") };
            Assert.False(HangfireDashboardAuthFilter.IsAllowed(plain));

            DefaultHttpContext loopback = new DefaultHttpContext();
            loopback.Connection.RemoteIpAddress = IPAddress.Loopback;
            Assert.False(HangfireDashboardAuthFilter.IsAllowed(loopback));
        }

        // ---- logging middleware
        private class CapturingLog : IResponse_Request
        {
            public string? Request, Response, User;
            public Task<int> RequestSaveAsync(string Scheme, string Path, string QueryString, string Userid, string request)
            {
                Request = request; User = Userid; return Task.FromResult(1);
            }
            public Task ResponseSaveAsync(string Userid, string response, int RequestId)
            {
                Response = response; return Task.CompletedTask;
            }
        }

        [Fact]
        public async Task LoggingMiddleware_BoundsBodies_AndRecordsUserId()
        {
            CapturingLog log = new CapturingLog();
            byte[] big = Encoding.UTF8.GetBytes(new string('a', 1_000_000));
            DefaultHttpContext ctx = new DefaultHttpContext();
            ctx.Request.Body = new MemoryStream(big);
            ctx.Request.ContentLength = null; // chunked
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(AppClaims.UserId, "11") }, "Bearer"));
            string? seenByNext = null;

            RequestResponseLoggingMiddleware mw = new RequestResponseLoggingMiddleware(async c =>
            {
                seenByNext = await new StreamReader(c.Request.Body).ReadToEndAsync();
                await c.Response.WriteAsync(new string('b', 500_000));
            });
            ctx.Response.Body = new MemoryStream();
            await mw.Invoke(ctx, log);

            Assert.Equal(1_000_000, seenByNext!.Length);                       // the app still sees the whole body
            Assert.InRange(log.Request!.Length, 1, RequestResponseLoggingMiddleware.MaxLoggedChars + 64);
            Assert.InRange(log.Response!.Length, 1, RequestResponseLoggingMiddleware.MaxLoggedChars + 64);
            Assert.Equal("11", log.User);
            Assert.Equal(500_000, ctx.Response.Body.Length);                    // the client still gets the whole response
        }

        // ---- model validation
        [Fact]
        public void ApiBehavior_ModelStateFilter_IsEnabled()
        {
            ApiBehaviorOptions o = new ApiBehaviorOptions();
            StartupProj.ConfigureApiBehavior(o);
            Assert.False(o.SuppressModelStateInvalidFilter);
            MvcOptions m = new MvcOptions();
            StartupProj.ConfigureMvc(m);
            Assert.True(m.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes);
        }

        private static IList<ValidationResult> Check(object model)
        {
            List<ValidationResult> r = new List<ValidationResult>();
            Validator.TryValidateObject(model, new ValidationContext(model), r, validateAllProperties: true);
            return r;
        }

        [Fact]
        public void LoginModel_RequiresEmailAndPassword()
        {
            Assert.NotEmpty(Check(new LoginDetails_Lst { LoginEmail = "not-an-email", Password = "x" }));
            Assert.NotEmpty(Check(new LoginDetails_Lst { LoginEmail = "a@b.co", Password = "" }));
            Assert.NotEmpty(Check(new LoginDetails_Lst { LoginEmail = "a@b.co", Password = new string('p', 5000) }));
            Assert.Empty(Check(new LoginDetails_Lst { LoginEmail = "a@b.co", Password = "secret" }));
        }

        [Fact]
        public void UserAndOrgModels_RejectBadInput()
        {
            Assert.NotEmpty(Check(new Adm_User_InstUpd { LoginMail = "nope", FirstName = "a", LastName = "b" }));
            Assert.NotEmpty(Check(new Adm_User_InstUpd { LoginMail = "a@b.co", FirstName = new string('n', 500), LastName = "b" }));
            Assert.Empty(Check(new Adm_User_InstUpd { LoginMail = "a@b.co", FirstName = "a", LastName = "b" }));
            Assert.NotEmpty(Check(new Adm_Org_InstUpd { OrgName = "", OrgEmail = "a@b.co" }));
            Assert.NotEmpty(Check(new Adm_Org_InstUpd { OrgName = "o", OrgEmail = "bad" }));
            Assert.Empty(Check(new Adm_Org_InstUpd { OrgName = "o", OrgEmail = "a@b.co" }));
        }
    }
}
