using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Dapper;
using MediatR;
using System.Net;

namespace User_Command.AdminRole.InsertUpdate
{
    public class Adm_Role_InstUpd : IRequest<Response>
    {
        public int RoleId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int OrgProdId { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int UserId { get; set; }

        public class Adm_Role_InstUpdHandler : IRequestHandler<Adm_Role_InstUpd, Response>
        {
            private readonly INotificationMsg notification;
            private readonly IDapper<Response> dapper;
            private readonly ICurrentUser currentUser;

            public Adm_Role_InstUpdHandler(INotificationMsg notification,
                IDapper<Response> dapper,
                ICurrentUser currentUser
                )
            {
                this.notification = notification;
                this.dapper = dapper;
                this.currentUser = currentUser;
            }

            public async Task<Response> Handle(Adm_Role_InstUpd request, CancellationToken cancellationToken)
            {
                Response response = new Response();
                DynamicParameters param = new();

                param.Add("@RoleId", request.RoleId);
                param.Add("@OrgProdId", currentUser.OrgProdId);
                param.Add("@RoleName", request.RoleName);
                param.Add("@IsActive", request.IsActive);
                param.Add("@UserId", currentUser.UserId);

                response.ResponseObject = await dapper.ExecuteScalarAsync("sp_AdminRole_InsertUpdate", param, System.Data.CommandType.StoredProcedure);
                return response;
            }
        }
    }
}