
using GComm.Core.Web;
using GComm.EBay.NotificationApi.Dtos;
using GComm.EBay.NotificationApi.Services;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class NotificationsController : BaseApiController
    {
        private readonly IEBayApiService EBayApiService;
        public NotificationsController(ILogger<NotificationsController> logger, IEBayApiService ebayApiService)
            : base(logger)
        {
            EBayApiService = ebayApiService;
        }

        [HttpGet]
        public ActionResult<ChallengeApiResponse> Get([FromQuery(Name = "challenge_code")]string challengeCode)
        {
            var respObj = EBayApiService.GetChallengeResponse(challengeCode);
            Logger.LogInformation($"Response {JsonConvert.SerializeObject(respObj)}");
            return respObj;
        }
        
        [HttpPost]
        public ActionResult Post([FromHeader(Name = "X-EBAY-SIGNATURE")] string signature, [FromBody]Message message)
        {
            Logger.LogInformation($"Request Body  {JsonConvert.SerializeObject(message)}, Request Header Signature : {signature}");
            if (!EBayApiService.Validate(message, signature))
            {
                Logger.LogInformation($"Invalid Signature returning statusCode 412");
                return StatusCode(412, "Invalid Signature");
            }
            else
            {
                Logger.LogInformation($"Signature validated successfully {signature} for Request Body  {JsonConvert.SerializeObject(message)}");
            }
            EBayApiService.SaveNotification(message);
            return Ok();
        }
    }
}
