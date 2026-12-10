using Application_Common;
using Application_Core.Notification;
using Application_Core.Repositories;
using Application_Core.Security;
using Dapper;
using MediatR;
using System.Net;

namespace User_Command.AdminBranch.InsertUpdate
{
    public class Adm_Bran_InstUpd : IRequest<Response>
    {
        public int BranchId { get; set; }
        public int CompId { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int OrgProdId { get; set; }
        public string BranchName { get; set; }
        public string Address1 { get; set; }
        public string Address2 { get; set; }
        public string Address3 { get; set; }
        public bool IsHo { get; set; }
        public bool IsActive { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public int UserId { get; set; }

        public class Adm_Bran_InstUpdHandler : IRequestHandler<Adm_Bran_InstUpd, Response>
        {
            private readonly INotificationMsg notification;
            private readonly IDapper<Response> dapper;
            private readonly ICurrentUser currentUser;

            public Adm_Bran_InstUpdHandler(INotificationMsg notification,
                IDapper<Response> dapper,
                ICurrentUser currentUser
                )
            {
                this.notification = notification;
                this.dapper = dapper;
                this.currentUser = currentUser;
            }

            public async Task<Response> Handle(Adm_Bran_InstUpd request, CancellationToken cancellationToken)
            {
                Response response = new Response();
                DynamicParameters param = new();

                param.Add("@BranchId", request.BranchId);
                param.Add("@CompId", request.CompId);
                param.Add("@OrgProdId", currentUser.OrgProdId);
                param.Add("@BranchName", request.BranchName);
                param.Add("@Address1", request.Address1);
                param.Add("@Address2", request.Address2);
                param.Add("@Address3", request.Address3);
                param.Add("@IsHo", request.IsHo);
                param.Add("@IsActive", request.IsActive);
                param.Add("@UserId", currentUser.UserId);

                response.ResponseObject = await dapper.ExecuteScalarAsync("sp_AdminBranch_InsertUpdate", param, System.Data.CommandType.StoredProcedure);
                return response;
            }
        }
    }
}