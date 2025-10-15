using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationApi.Dtos
{
    public class BaseNotification
    {
        [JsonProperty(PropertyName = "notificationId")]
        public string NotificationId { get; set; }

        [JsonProperty(PropertyName = "eventDate")]
        public string EventDate { get; set; }

        [JsonProperty(PropertyName = "publishDate")]
        public string PublishDate { get; set; }

        [JsonProperty(PropertyName = "publishAttemptCount")]
        public int PublishAttemptCount { get; set; }

        [JsonProperty(PropertyName = "data")]
        public dynamic NotificationData { get; set; }
    }
}
