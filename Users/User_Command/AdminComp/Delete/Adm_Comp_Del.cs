using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Dapper;
using MediatR;
using System.Net;

namespace User_Command.AdminComp.Delete
{
    public class Adm_Comp_Del : IRequest<Response>
    {
        public int CompId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int OrgProdId { get; set; }

        public class Adm_Comp_DelHandler : IRequestHandler<Adm_Comp_Del, Response>
        {
            private readonly INotificationMsg notification;
            private readonly IDapper<Response> dapper;
            private readonly ICurrentUser currentUser;

            public Adm_Comp_DelHandler(INotificationMsg notification,
                IDapper<Response> dapper,
                ICurrentUser currentUser
                )
            {
                this.notification = notification;
                this.dapper = dapper;
                this.currentUser = currentUser;
            }

            public async Task<Response> Handle(Adm_Comp_Del request, CancellationToken cancellationToken)
            {
                Response response = new Response();
                DynamicParameters param = new();

                param.Add("@CompId", request.CompId);
                param.Add("@OrgProdId", currentUser.OrgProdId);

                response.ResponseObject = await dapper.ExecuteScalarAsync("sp_AdminCompany_Delete", param, System.Data.CommandType.StoredProcedure);
                return response;
            }
        }
    }
}