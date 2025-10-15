using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class ChallengeApiResponse
    {
        public ChallengeApiResponse(string hashedString)
        {
            ChallengeResponse = hashedString;
        }

        [JsonProperty("challengeResponse")]
        public string ChallengeResponse { get; set; }
    }
}