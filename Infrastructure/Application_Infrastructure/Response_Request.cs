using Application_Common;
using Application_Core;
using Application_Core.Repositories;
using Dapper;
using Microsoft.Extensions.Logging;
using System.Data;

namespace Application_Infrastructure
{
    public class Response_Request : IResponse_Request
    {
        private readonly ILogger<Response_Request> logger;
        private readonly IDapper<Response_Request> dapper;

        public Response_Request(ILogger<Response_Request> logger, IDapper<Response_Request> dapper)
        {
            this.logger = logger;
            this.dapper = dapper;
        }

        public async Task<int> RequestSaveAsync(string Scheme, string Path, string QueryString, string Userid, string Request)
        {
            try
            {
                const string Query = "Insert Into APIRequest(Scheme, Path, QueryString, Userid, Request, RequestDate) Values (@Scheme, @Path, @QueryString, @Userid, @Request, GETDATE()); SELECT CAST(SCOPE_IDENTITY() as int)";

                DynamicParameters param = new DynamicParameters();
                param.Add("Scheme", Scheme, DbType.String);
                param.Add("Path", Path, DbType.String);
                param.Add("QueryString", LogRedactor.Redact(QueryString), DbType.String);
                param.Add("Userid", ParseUserId(Userid), DbType.Int32);
                param.Add("Request", LogRedactor.Redact(Request), DbType.String);

                string id = await dapper.ExecuteScalarAsync(Query, param, CommandType.Text, APISetting.LogDBConnection);
                return int.Parse(id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
            }
            return 0;
        }

        public async Task ResponseSaveAsync(string Userid, string Response, int RequestId)
        {
            try
            {
                bool res = Response.Contains("ResponseStatus\": true,") || Response.Contains("ResponseStatus\":true,");

                const string Query = "Insert Into APIResponse(Response, RequestId, ResponseDate, ReponseStatus,  UserId) Values (@Response, @RequestId, GETDATE(), @ReponseStatus, @UserId); SELECT CAST(SCOPE_IDENTITY() as int)";

                DynamicParameters param = new DynamicParameters();
                param.Add("Response", LogRedactor.Redact(Response), DbType.String);
                param.Add("RequestId", RequestId, DbType.Int32);
                param.Add("ReponseStatus", res, DbType.Boolean);
                param.Add("UserId", ParseUserId(Userid), DbType.Int32);

                await dapper.ExecuteScalarAsync(Query, param, CommandType.Text, APISetting.LogDBConnection);
            }
            catch (Exception ex)
            {
                logger.LogError(ex.Message);
            }
        }

        // The log tables store the user id as int; anything non-numeric is stored as NULL, never as SQL text.
        private static int? ParseUserId(string userid) => int.TryParse(userid, out int id) ? id : null;
    }
}
