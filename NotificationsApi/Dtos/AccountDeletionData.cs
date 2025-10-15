using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class AccountDeletionData
    {
        [JsonProperty("username")]
        public string UserName { get; set; }

        [JsonProperty("userId")]
        public string UserId { get; set; }

        [JsonProperty("eiasToken")]
        public string EiasToken { get; set; }
    }
}
