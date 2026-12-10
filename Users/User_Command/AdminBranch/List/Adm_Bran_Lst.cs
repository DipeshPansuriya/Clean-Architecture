using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Dapper;
using MediatR;
using System.Net;

namespace User_Command.AdminBranch.List
{
    public class Adm_Bran_Lst : IRequest<Response>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public int OrgProdId { get; set; }

        public class Adm_Bran_LstHandler : IRequestHandler<Adm_Bran_Lst, Response>
        {
            private readonly INotificationMsg notification;
            private readonly IDapper<Response> dapper;
            private readonly ICurrentUser currentUser;

            public Adm_Bran_LstHandler(INotificationMsg notification,
                IDapper<Response> dapper,
                ICurrentUser currentUser
                )
            {
                this.notification = notification;
                this.dapper = dapper;
                this.currentUser = currentUser;
            }

            public async Task<Response> Handle(Adm_Bran_Lst request, CancellationToken cancellationToken)
            {
                Response response = new Response();
                DynamicParameters param = new();

                param.Add("@OrgProdId", currentUser.OrgProdId);

                response.ResponseObject = (await dapper.GetDataListAsync<Adm_Bran_Lst_DTO>("sp_AdminBranch_List", param, System.Data.CommandType.StoredProcedure)).ToList();
                return response;
            }
        }
    }
}