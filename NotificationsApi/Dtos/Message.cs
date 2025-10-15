using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class Message
    {
        [JsonProperty(PropertyName = "metadata")]
        public MetaData Metadata { get; set; }

        [JsonProperty(PropertyName = "notification")]
        public BaseNotification Notification { get; set; }
    }
}
