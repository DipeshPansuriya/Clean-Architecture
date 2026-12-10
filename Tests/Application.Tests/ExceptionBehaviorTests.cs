using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Application_Infrastructure.Security;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using User_Command;
using User_Command.AdminUser.List;
using Xunit;

namespace Application.Tests
{
    public class ExceptionBehaviorTests
    {
        private static ServiceProvider Build(CapturingDapper db, ICurrentUser user)
        {
            ServiceCollection s = new ServiceCollection();
            s.AddLogging();
            s.AddUserCommand();
            s.AddExceptionBehavior();
            s.AddSingleton<IDapper<Response>>(db);
            s.AddSingleton<INotificationMsg>(new NoopNotification());
            s.AddSingleton(user);
            return s.BuildServiceProvider();
        }

        [Fact]
        public async Task HandlerException_IsLogged_NotReturned()
        {
            CapturingDapper db = new CapturingDapper { Throw = new InvalidOperationException("Server=db01;Object sp_AdminUser_List;Password=hunter2") };
            using ServiceProvider sp = Build(db, new FakeUser());

            Response r = await sp.GetRequiredService<IMediator>().Send(new Adm_User_Lst());

            Assert.False(r.ResponseStatus);
            Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
            Assert.Equal(ExceptionBehavior<Adm_User_Lst, Response>.GenericMessage, r.ResponseObject);
            Assert.DoesNotContain("hunter2", r.ResponseObject!.ToString());
            Assert.DoesNotContain("db01", r.ResponseObject!.ToString());
        }

        [Fact]
        public async Task MissingTenantClaim_IsForbidden_AndNeverReachesDb()
        {
            CapturingDapper db = new CapturingDapper();
            using ServiceProvider sp = Build(db, new NoClaimUser());

            Response r = await sp.GetRequiredService<IMediator>().Send(new Adm_User_Lst { OrgProdId = 99 });

            Assert.False(r.ResponseStatus);
            Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
            Assert.Null(db.Params);
        }

        private class NoClaimUser : ICurrentUser
        {
            public int UserId => throw new UnauthorizedAccessException();
            public int OrgProdId => throw new UnauthorizedAccessException();
        }

        [Fact]
        public void NoHandlerSourceReturnsRawExceptionText()
        {
            string root = FindRepoRoot();
            string[] offenders = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains("/obj/") && !f.Contains("/bin/") && !f.Contains("/Tests/"))
                .Where(f => File.ReadAllText(f).Contains("ResponseObject = ex.Message"))
                .Select(f => Path.GetRelativePath(root, f))
                .ToArray();
            Assert.Empty(offenders);
        }

        internal static string FindRepoRoot()
        {
            DirectoryInfo? d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "Application.sln"))) d = d.Parent;
            return d!.FullName;
        }
    }
}
