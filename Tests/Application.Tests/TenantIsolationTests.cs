using API_Login.Controllers;
using API_Login.Handler;
using Application_Common;
using Application_Core.Repositories;
using Application_Core.Security;
using Login_Command.List;
using Login_Command.Model;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using User_Command.AdminOrg.InsertUpdate;
using User_Command.AdminUser.List;
using Xunit;

namespace Application.Tests
{
    public class TenantIsolationTests
    {
        private const int BodyOrg = 99;
        private const int BodyUser = 77;

        public static IEnumerable<object[]> TenantRequests() =>
            typeof(Adm_Org_InstUpd).Assembly.GetTypes()
                .Where(t => t.Namespace!.StartsWith("User_Command.Admin") && t != typeof(Adm_Org_InstUpd)
                    && t.GetProperty("OrgProdId") != null && typeof(IBaseRequest).IsAssignableFrom(t))
                .Select(t => new object[] { t });

        [Theory]
        [MemberData(nameof(TenantRequests))]
        public async Task Handler_UsesOrgFromToken_NotBody(Type requestType)
        {
            CapturingDapper db = new CapturingDapper();
            FakeUser user = new FakeUser { OrgProdId = 5, UserId = 11 };
            object request = Activator.CreateInstance(requestType)!;
            requestType.GetProperty("OrgProdId")!.SetValue(request, BodyOrg);
            PropertyInfo? bodyUser = requestType.GetProperty("UserId");
            bodyUser?.SetValue(request, BodyUser);

            Type handlerType = requestType.GetNestedTypes().Single(n => n.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)));
            object handler = Activator.CreateInstance(handlerType, new NoopNotification(), db, user)!;
            Task<Response> task = (Task<Response>)handlerType.GetMethod("Handle")!.Invoke(handler, new[] { request, CancellationToken.None })!;
            Response res = await task;

            Assert.True(res.ResponseStatus);
            Assert.Equal(5, db.Get<int>("@OrgProdId"));

            bool targetsAnotherUser = requestType.Name.StartsWith("Adm_User_");
            if (bodyUser != null)
            {
                // Adm_User_* carry the TARGET user in the body (org scoping comes from the token); other commands carry the acting user.
                Assert.Equal(targetsAnotherUser ? BodyUser : 11, db.Get<int>("@UserId"));
            }
        }

        private static readonly Jwt TestJwt = new Jwt { Key = new string('k', 40), Issuer = "iss", Audience = "aud" };

        [Fact]
        public void Token_CarriesUserOrgRoleAndId_NotEmptyClaims()
        {
            UserInfo info = new UserInfo
            {
                UserId = 11,
                OrgProdId = 5,
                ParentMenu = new List<UserRightDtl> { new UserRightDtl { RoleName = "Admin" }, new UserRightDtl { RoleName = "Admin" }, new UserRightDtl { RoleName = "Clerk" } }
            };

            string token = new JWTHandler(TestJwt).GenerateJSONWebToken(info);
            JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

            Assert.Equal("11", jwt.Claims.Single(c => c.Type == AppClaims.UserId).Value);
            Assert.Equal("5", jwt.Claims.Single(c => c.Type == AppClaims.OrgProdId).Value);
            Assert.Equal("11", jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
            Assert.Equal(new[] { "Admin", "Clerk" }, jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value).OrderBy(x => x));
            Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Jti);
            Assert.Equal("aud", jwt.Audiences.Single());
            Assert.NotEqual(jwt.Issuer, jwt.Audiences.Single());
        }

        [Fact]
        public void Token_UsesUtcExpiry_AtMost60Minutes()
        {
            string token = new JWTHandler(TestJwt).GenerateJSONWebToken(new UserInfo { UserId = 1, OrgProdId = 1 });
            JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            Assert.InRange(jwt.ValidTo, DateTime.UtcNow.AddMinutes(58), DateTime.UtcNow.AddMinutes(61));
        }

        private class FakeMediator : IMediator
        {
            public object? Result;
            public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => Task.FromResult((TResponse)Result!);
            public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => Task.CompletedTask;
            public Task<object?> Send(object request, CancellationToken cancellationToken = default) => Task.FromResult(Result);
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task Publish(object notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
            public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => Task.CompletedTask;
        }

        [Fact]
        public async Task Login_DoesNotIssueToken_WhenUserInfoIsNull()
        {
            ServiceCollection services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton<IMediator>(new FakeMediator { Result = new Response { ResponseStatus = true, ResponseObject = null } });
            LoginController c = new LoginController
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() } }
            };

            ActionResult<Response> r = await c.Login(new LoginDetails_Lst { LoginEmail = "a@b.c", Password = "x" });

            Assert.IsType<BadRequestObjectResult>(r.Result);
        }
    }
}
