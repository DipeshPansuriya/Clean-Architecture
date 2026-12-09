using Application_Infrastructure.Startup_Proj;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Security.Claims;
using System.Text;
using Xunit;

namespace Application.Tests
{
    public class StartupHardeningTests
    {
        private static async Task<(int Status, string Body)> RunHandler(Exception ex)
        {
            DefaultHttpContext ctx = new DefaultHttpContext();
            ctx.Response.Body = new MemoryStream();
            ctx.Features.Set<IExceptionHandlerFeature>(new ExceptionHandlerFeature { Error = ex });

            await StartupProj.WriteErrorAsync(ctx);

            ctx.Response.Body.Position = 0;
            return (ctx.Response.StatusCode, Encoding.UTF8.GetString(((MemoryStream)ctx.Response.Body).ToArray()));
        }

        [Fact]
        public async Task ErrorHandler_DoesNotLeakExceptionText()
        {
            (int status, string body) = await RunHandler(new InvalidOperationException("Server=db01;Password=hunter2 failed"));

            Assert.Equal((int)HttpStatusCode.ServiceUnavailable, status);
            Assert.DoesNotContain("hunter2", body);
            Assert.DoesNotContain("db01", body);
            Assert.False(string.IsNullOrWhiteSpace(body));
        }

        [Fact]
        public async Task ErrorHandler_ArgumentException_Is400_WithoutText()
        {
            (int status, string body) = await RunHandler(new ArgumentException("secret detail"));

            Assert.Equal((int)HttpStatusCode.BadRequest, status);
            Assert.DoesNotContain("secret detail", body);
        }

        [Fact]
        public void HangfireFilter_DeniesAnonymousRemote()
        {
            DefaultHttpContext ctx = new DefaultHttpContext();
            ctx.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");

            Assert.False(HangfireDashboardAuthFilter.IsAllowed(ctx));
        }

        [Fact]
        public void HangfireFilter_AllowsAuthenticatedUser()
        {
            DefaultHttpContext ctx = new DefaultHttpContext();
            ctx.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "a") }, "Bearer"));

            Assert.True(HangfireDashboardAuthFilter.IsAllowed(ctx));
        }

        [Fact]
        public void HangfireFilter_AllowsDirectLoopback_ButNotProxiedLoopback()
        {
            DefaultHttpContext direct = new DefaultHttpContext();
            direct.Connection.RemoteIpAddress = IPAddress.Loopback;
            Assert.True(HangfireDashboardAuthFilter.IsAllowed(direct));

            DefaultHttpContext proxied = new DefaultHttpContext();
            proxied.Connection.RemoteIpAddress = IPAddress.Loopback;
            proxied.Request.Headers["X-Forwarded-For"] = "203.0.113.9";
            Assert.False(HangfireDashboardAuthFilter.IsAllowed(proxied));
        }
    }
}
