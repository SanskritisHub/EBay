using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class PublicKey
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("algorithm")]
        public string Algorithm { get; set; }

        [JsonProperty("digest")]
        public string Digest { get; set; }
    }
}
