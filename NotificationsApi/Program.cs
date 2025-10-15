using System;
using System.IO;
using System.Threading.Tasks;

using GComm.Core.Web;
using GComm.EBay.NotificationsApi;

using Newtonsoft.Json;


namespace GComm.EBay.NotificationApi
{
    public class Program : BaseProgram
    {
        public static int Main(string[] args)
        {
            return BaseInit<Startup>(args);
        }
    }
}
