using Application_Core.Repositories;
using Application_Infrastructure;
using Dapper;
using Microsoft.Extensions.Logging.Abstractions;
using System.Data;
using Xunit;

namespace Application.Tests
{
    internal class FakeDapper : IDapper<Response_Request>
    {
        public string? Sql;
        public DynamicParameters? Params;

        public void Dispose() { }

        public Task<string> ExecuteScalarAsync(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!)
        {
            Sql = Query;
            Params = param;
            return Task.FromResult("7");
        }

        public Task<int> ExecuteAsync(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!) => throw new NotSupportedException();
        public Task<IEnumerable<T>> GetDataListAsync<T>(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!) => throw new NotSupportedException();
        public Task<DataSet> GetDataSetAsync(string Query, DynamicParameters param, CommandType commandType, string SQLConnectionstr = null!) => throw new NotSupportedException();
    }

    public class ResponseRequestTests
    {
        private const string Evil = "x'); DROP TABLE APIRequest; --";

        [Fact]
        public async Task RequestSave_UsesParameters_NotConcatenation()
        {
            FakeDapper db = new FakeDapper();
            Response_Request sut = new Response_Request(NullLogger<Response_Request>.Instance, db);

            int id = await sut.RequestSaveAsync("https", Evil, "?a=" + Evil, Evil, "{\"a\":\"" + Evil + "\"}");

            Assert.Equal(7, id);
            Assert.DoesNotContain("DROP TABLE", db.Sql);
            Assert.Contains("@Path", db.Sql);
            Assert.Equal(Evil, db.Params!.Get<string>("Path"));
            Assert.Equal("?a=" + Evil, db.Params.Get<string>("QueryString"));
            Assert.Null(db.Params.Get<int?>("Userid")); // Userid column is int; non-numeric input is dropped, never sent as SQL
        }

        [Fact]
        public async Task RequestSave_RedactsPasswordInBody()
        {
            FakeDapper db = new FakeDapper();
            Response_Request sut = new Response_Request(NullLogger<Response_Request>.Instance, db);

            await sut.RequestSaveAsync("https", "h/login", "", "", "{\"Email\":\"a@b.c\",\"Password\":\"hunter2\"}");

            string logged = db.Params!.Get<string>("Request");
            Assert.DoesNotContain("hunter2", logged);
            Assert.Contains("a@b.c", logged);
        }

        [Fact]
        public async Task ResponseSave_UsesParameters_AndRedactsToken()
        {
            FakeDapper db = new FakeDapper();
            Response_Request sut = new Response_Request(NullLogger<Response_Request>.Instance, db);

            await sut.ResponseSaveAsync("42", "{\"ResponseStatus\": true,\"token\":\"abc.def.ghi\"}", 5);

            Assert.Contains("@Response", db.Sql);
            Assert.DoesNotContain("abc.def.ghi", db.Params!.Get<string>("Response"));
            Assert.Equal(42, db.Params.Get<int?>("UserId"));
            Assert.Equal(5, db.Params.Get<int>("RequestId"));
            Assert.True(db.Params.Get<bool>("ReponseStatus"));
        }
    }

    public class LogRedactorTests
    {
        [Theory]
        [InlineData("{\"password\":\"p1\"}", "p1")]
        [InlineData("{\"Pwd\" : \"p\\\"1\"}", "p\\\"1")]
        [InlineData("{\"user\":{\"clientSecret\":\"s3\"}}", "s3")]
        [InlineData("{\"accessToken\":\"t0k\",\"refresh_token\":\"r3f\"}", "t0k")]
        [InlineData("{\"Password\":12345}", "12345")]
        [InlineData("Email=a%40b.c&Password=p%40ss&x=1", "p%40ss")]
        [InlineData("?a=1&token=abc123", "abc123")]
        public void Redact_RemovesSecretValue(string input, string secret)
        {
            string output = LogRedactor.Redact(input);
            Assert.DoesNotContain(secret, output);
        }

        [Fact]
        public void Redact_KeepsOtherFields_AndNullSafe()
        {
            string output = LogRedactor.Redact("{\"Email\":\"a@b.c\",\"Password\":\"p\",\"Name\":\"n\"}");
            Assert.Contains("a@b.c", output);
            Assert.Contains("\"Name\":\"n\"", output);
            Assert.Equal(string.Empty, LogRedactor.Redact(null));
        }
    }
}
