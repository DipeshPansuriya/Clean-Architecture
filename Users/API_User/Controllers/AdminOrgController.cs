using Application_Common;
using Application_Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using User_Command.AdminOrg.InsertUpdate;

namespace API_Users.Controllers
{
    [Authorize(Policy = AuthPolicies.PlatformAdmin)]
    public class AdminOrgController : BaseController<AdminOrgController>
    {
        [HttpPost]
        public async Task<ActionResult<Response>> CreateUpdate([FromBody] Adm_Org_InstUpd cmd)
        {
            Response res = new Response();
            if (cmd != null)
            {
                cmd.IsFreshSetup = false;
                res = await Mediator.Send(cmd);

                if (res.ResponseStatus)
                {
                    return Ok(res);
                }
            }
            else
            {
                res.StatusCode = System.Net.HttpStatusCode.NotAcceptable;
                res.ResponseStatus = false;
                res.ResponseObject = "Command is null";
            }
            return BadRequest(res);
        }
    }
}