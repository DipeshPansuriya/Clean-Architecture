using Application_Common;
using Application_Core.Repositories;
using Application_Core.Security;
using Application_Core.Notification;
using Dapper;
using System.Data;
using System.Security.Claims;

namespace Application.Tests
{
    internal class CapturingDapper : IDapper<Response>
    {
        public string? Query;
        public DynamicParameters? Params;
        public Exception? Throw;

        public void Dispose() { }

        public T? Get<T>(string name) => Params!.Get<T>(name);

        public bool Has(string name) => Params!.ParameterNames.Contains(name.TrimStart('@'));

        private void Capture(string q, DynamicParameters p)
        {
            Query = q;
            Params = p;
            if (Throw != null) throw Throw;
        }

        public Task<string> ExecuteScalarAsync(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!)
        {
            Capture(Query, param);
            return Task.FromResult("1");
        }

        public Task<int> ExecuteAsync(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!)
        {
            Capture(Query, param);
            return Task.FromResult(1);
        }

        public Task<IEnumerable<T>> GetDataListAsync<T>(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!)
        {
            Capture(Query, param);
            return Task.FromResult<IEnumerable<T>>(new List<T>());
        }

        public Task<DataSet> GetDataSetAsync(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!)
        {
            Capture(Query, param);
            return Task.FromResult(new DataSet());
        }
    }

    internal class FakeUser : ICurrentUser
    {
        public int UserId { get; set; } = 11;
        public int OrgProdId { get; set; } = 5;
    }

    internal class NoopNotification : INotificationMsg
    {
        public void SaveMailNotification(string From, string To, string Subject, string Body) { }
        public Task<bool> SendAsync(NotficationCls notfication) => Task.FromResult(true);
    }

    internal static class Principals
    {
        public static ClaimsPrincipal With(params string[] roles) =>
            new ClaimsPrincipal(new ClaimsIdentity(roles.Select(r => new Claim(ClaimTypes.Role, r)), "Bearer"));

        public static ClaimsPrincipal Anonymous() => new ClaimsPrincipal(new ClaimsIdentity());
    }
}
