using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using GComm.EBay.NotificationApi.Dtos;

namespace GComm.EBay.NotificationApi.Services
{
    public interface IEBayApiService
    {
        ChallengeApiResponse GetChallengeResponse(string challenge_code);

        bool Validate(Message message, string signatureHeader);

        bool SaveNotification(Message message);
    }
}
