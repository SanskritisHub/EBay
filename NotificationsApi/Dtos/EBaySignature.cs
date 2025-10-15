using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class EBaySignature
    {
        [JsonProperty("kid")]
        public string KeyId { get; set; }

        [JsonProperty("signature")]
        public string Signature { get; set; }
    }
}
