using API_Users.Controllers;
using Application_Common;
using Application_Core.Security;
using Application_Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using User_Command.AdminOrg.InsertUpdate;
using Xunit;

namespace Application.Tests
{
    [Collection("Statics")]
    public class AuthorizationTests
    {
        private static async Task<bool> Passes(string policy, System.Security.Claims.ClaimsPrincipal user)
        {
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            services.AddAppAuthorization(new AuthorizationSetting());
            using ServiceProvider sp = services.BuildServiceProvider();
            IAuthorizationService auth = sp.GetRequiredService<IAuthorizationService>();
            return (await auth.AuthorizeAsync(user, null, policy)).Succeeded;
        }

        [Fact]
        public async Task PlatformAdminPolicy_OnlyPlatformAdminRole()
        {
            Assert.True(await Passes(AuthPolicies.PlatformAdmin, Principals.With("PlatformAdmin")));
            Assert.False(await Passes(AuthPolicies.PlatformAdmin, Principals.With("Admin")));
            Assert.False(await Passes(AuthPolicies.PlatformAdmin, Principals.With()));
            Assert.False(await Passes(AuthPolicies.PlatformAdmin, Principals.Anonymous()));
        }

        [Fact]
        public async Task OrgAdminPolicy_AdminOrPlatformAdmin()
        {
            Assert.True(await Passes(AuthPolicies.OrgAdmin, Principals.With("Admin")));
            Assert.True(await Passes(AuthPolicies.OrgAdmin, Principals.With("PlatformAdmin")));
            Assert.False(await Passes(AuthPolicies.OrgAdmin, Principals.With("Clerk")));
            Assert.False(await Passes(AuthPolicies.OrgAdmin, Principals.Anonymous()));
        }

        [Fact]
        public void AdminOrgController_IsNotAnonymous_AndNeedsPlatformAdmin()
        {
            Type t = typeof(AdminOrgController);
            Assert.Null(t.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true));
            AuthorizeAttribute? a = t.GetCustomAttributes<AuthorizeAttribute>(inherit: false).FirstOrDefault();
            Assert.NotNull(a);
            Assert.Equal(AuthPolicies.PlatformAdmin, a!.Policy);
        }

        [Theory]
        [InlineData(typeof(AdminUserController))]
        [InlineData(typeof(AdminBranchController))]
        [InlineData(typeof(AdminCompController))]
        [InlineData(typeof(AdminRoleController))]
        public void WriteActions_NeedOrgAdmin(Type controller)
        {
            foreach (MethodInfo m in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                bool write = m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpPostAttribute>() != null
                    || m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpPutAttribute>() != null
                    || m.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpDeleteAttribute>() != null;
                if (write)
                {
                    Assert.Equal(AuthPolicies.OrgAdmin, m.GetCustomAttribute<AuthorizeAttribute>()?.Policy);
                }
            }
        }

        [Fact]
        public void CurrentUser_ReadsClaims_AndRejectsMissing()
        {
            DefaultHttpContext ctx = new DefaultHttpContext();
            ctx.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(new[]
            {
                new System.Security.Claims.Claim(AppClaims.UserId, "11"),
                new System.Security.Claims.Claim(AppClaims.OrgProdId, "5"),
            }, "Bearer"));
            CurrentUser cu = new CurrentUser(new HttpContextAccessor { HttpContext = ctx });
            Assert.Equal(11, cu.UserId);
            Assert.Equal(5, cu.OrgProdId);

            CurrentUser none = new CurrentUser(new HttpContextAccessor { HttpContext = new DefaultHttpContext() });
            Assert.Throws<UnauthorizedAccessException>(() => none.OrgProdId);
        }

        [Fact]
        public async Task OrgHandler_NeverUsesDefaultPassword_AndRequiresOneOnCreate()
        {
            CapturingDapper db = new CapturingDapper();
            Adm_Org_InstUpd.Adm_Org_InstHandler h = new Adm_Org_InstUpd.Adm_Org_InstHandler(new NoopNotification(), db);

            Response weak = await h.Handle(new Adm_Org_InstUpd { Id = 0, OrgName = "o", OrgEmail = "a@b.c", OrgProdcut = new(), AdminPassword = "123" }, default);
            Assert.False(weak.ResponseStatus);
            Assert.Null(db.Params);

            Response missing = await h.Handle(new Adm_Org_InstUpd { Id = 0, OrgName = "o", OrgEmail = "a@b.c", OrgProdcut = new() }, default);
            Assert.False(missing.ResponseStatus);
            Assert.Null(db.Params);

            Response ok = await h.Handle(new Adm_Org_InstUpd { Id = 0, OrgName = "o", OrgEmail = "a@b.c", OrgProdcut = new(), AdminPassword = "Str0ng-Passw0rd!" }, default);
            Assert.True(ok.ResponseStatus);
            Assert.Equal("Str0ng-Passw0rd!", db.Get<string>("@Pwd"));
        }

        [Fact]
        public async Task OrgHandler_Update_DoesNotResetPasswordToAKnownValue()
        {
            CapturingDapper db = new CapturingDapper();
            Adm_Org_InstUpd.Adm_Org_InstHandler h = new Adm_Org_InstUpd.Adm_Org_InstHandler(new NoopNotification(), db);

            Response r = await h.Handle(new Adm_Org_InstUpd { Id = 4, OrgName = "o", OrgEmail = "a@b.c", OrgProdcut = new() }, default);
            Assert.True(r.ResponseStatus);
            Assert.Null(db.Get<string>("@Pwd"));
        }
    }
}
