using Application_Common;
using Application_Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using User_Command.AdminComp.Delete;
using User_Command.AdminComp.InsertUpdate;
using User_Command.AdminComp.List;
using User_Command.AdminComp.Select;

namespace API_Users.Controllers
{
    public class AdminCompController : BaseController<AdminCompController>
    {
        [Authorize(Policy = AuthPolicies.OrgAdmin)]
        [HttpPost]
        public async Task<ActionResult<Response>> CreateUpdate([FromBody] Adm_Comp_InstUpd cmd)
        {
            Response res = new Response();
            if (cmd != null)
            {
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

        [HttpGet]
        public async Task<ActionResult<Response>> List([FromBody] Adm_Comp_Lst cmd)
        {
            Response res = new Response();
            if (cmd != null)
            {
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

        [HttpGet]
        public async Task<ActionResult<Response>> Select([FromBody] Adm_Comp_Select cmd)
        {
            Response res = new Response();
            if (cmd != null)
            {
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

        [Authorize(Policy = AuthPolicies.OrgAdmin)]
        [HttpPut]
        public async Task<ActionResult<Response>> Delete([FromBody] Adm_Comp_Del cmd)
        {
            Response res = new Response();
            if (cmd != null)
            {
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