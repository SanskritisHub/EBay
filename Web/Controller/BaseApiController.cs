using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace GComm.Core.Web
{
    public class BaseApiController : ControllerBase
    {
        protected readonly ILogger Logger;
        public BaseApiController(ILogger logger)
        {
            Logger = logger;
        }

        protected string GetClientIPAddress()
        {
            if (Request.Headers["REMOTE_ADDR"].Count > 0)
            {
                return Request.Headers["REMOTE_ADDR"].ToArray()[0];
            }
            return "127.0.0.1";
        }
    }
}
