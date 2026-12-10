using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Dapper;
using MediatR;
using System.Net;
using User_Command.AdminBranch.List;

namespace User_Command.AdminRole.List
{
    public class Adm_Role_Lst : IRequest<Response>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public int OrgProdId { get; set; }

        public class Adm_Role_LstHandler : IRequestHandler<Adm_Role_Lst, Response>
        {
            private readonly INotificationMsg notification;
            private readonly IDapper<Response> dapper;
            private readonly ICurrentUser currentUser;

            public Adm_Role_LstHandler(INotificationMsg notification,
                IDapper<Response> dapper,
                ICurrentUser currentUser
                )
            {
                this.notification = notification;
                this.dapper = dapper;
                this.currentUser = currentUser;
            }

            public async Task<Response> Handle(Adm_Role_Lst request, CancellationToken cancellationToken)
            {
                Response response = new Response();
                DynamicParameters param = new();

                param.Add("@OrgProdId", currentUser.OrgProdId);

                response.ResponseObject = (await dapper.GetDataListAsync<Adm_Role_Lst_DTO>("sp_AdminRole_List", param, System.Data.CommandType.StoredProcedure)).ToList();
                return response;
            }
        }
    }
}