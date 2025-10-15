using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class MetaData
    {
        [JsonProperty("topic")]
        public string Topic { get; set; }

        [JsonProperty("schemaVersion")]
        public string SchemaVersion { get; set; }

        [JsonProperty("deprecated")]
        public bool Deprecated { get; set; }
    }
}
