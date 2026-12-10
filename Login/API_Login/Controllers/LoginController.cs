using API_Login.Handler;
using Application_Common;
using Login_Command.List;
using Login_Command.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_Login.Controllers
{
    [AllowAnonymous]
    public class LoginController : BaseController<LoginController>
    {
        [AllowAnonymous]
        [HttpPost]
        public async Task<ActionResult<Response>> Login([FromBody] LoginDetails_Lst cmd)
        {
            Response res = new Response();
            if (cmd != null)
            {
                res = await Mediator.Send(cmd);
                if (res.ResponseStatus)
                {
                    UserInfo data = GenericFunction.ObjectToClass<UserInfo>(res.ResponseObject);
                    if (data == null || data.UserId <= 0 || data.OrgProdId <= 0)
                    {
                        // No user/tenant found: never issue a token.
                        res.ResponseStatus = false;
                        res.ResponseObject = "Invalid login";
                        res.StatusCode = System.Net.HttpStatusCode.BadRequest;
                        return BadRequest(res);
                    }

                    data.Token = new JWTHandler().GenerateJSONWebToken(data);
                    res.ResponseObject = data;
                    return Ok(res);
                }
            }
            else
            {
                res.StatusCode = System.Net.HttpStatusCode.NotAcceptable;
                res.ResponseStatus = false;
                res.ResponseObject = "Command is null";
            }
            res.StatusCode = System.Net.HttpStatusCode.BadRequest;
            return BadRequest(res);
        }
    }
}