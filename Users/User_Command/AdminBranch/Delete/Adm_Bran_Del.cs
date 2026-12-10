using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Dapper;
using MediatR;
using System.Net;

namespace User_Command.AdminBranch.Delete
{
    public class Adm_Bran_Del : IRequest<Response>
    {
        public int BranchId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int OrgProdId { get; set; }

        public class Adm_Bran_DelHandler : IRequestHandler<Adm_Bran_Del, Response>
        {
            private readonly INotificationMsg notification;
            private readonly IDapper<Response> dapper;
            private readonly ICurrentUser currentUser;

            public Adm_Bran_DelHandler(INotificationMsg notification,
                IDapper<Response> dapper,
                ICurrentUser currentUser
                )
            {
                this.notification = notification;
                this.dapper = dapper;
                this.currentUser = currentUser;
            }

            public async Task<Response> Handle(Adm_Bran_Del request, CancellationToken cancellationToken)
            {
                Response response = new Response();
                DynamicParameters param = new();

                param.Add("@BranchId", request.BranchId);
                param.Add("@OrgProdId", currentUser.OrgProdId);

                response.ResponseObject = await dapper.ExecuteScalarAsync("sp_AdminBranch_Delete", param, System.Data.CommandType.StoredProcedure);
                return response;
            }
        }
    }
}