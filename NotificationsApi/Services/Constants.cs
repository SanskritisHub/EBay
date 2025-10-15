using System.Collections.Generic;

namespace GComm.EBay.NotificationsApi
{
    public class Constants
    {
        public static readonly string Production = "PRODUCTION";
        public static readonly string Sandbox = "SANDBOX";

        private static readonly Dictionary<string, string> EndPoints = new Dictionary<string, string> 
        {
            { Constants.Production, "https://api.ebay.com/commerce/notification/v1/public_key/" },
            { Constants.Sandbox, "https://api.sandbox.ebay.com/commerce/notification/v1/public_key/" }
        };

        public static readonly string Bearer = "Bearer ";
        public static readonly string Authorization = "Authorization";
        public static readonly List<string> scopes = new List<string> { "https://api.ebay.com/oauth/api_scope" };

        public static string GetEndPoints(string key)
        {
            string url;
            EndPoints.TryGetValue(key, out url);
            return url;
        }

        public static readonly string KeyPattern = @"-----BEGIN PUBLIC KEY-----(.*?)-----END PUBLIC KEY-----";
        public static readonly string Algorithm = "{0}WITH{1}";

        public static readonly string DEV_ID = "devid";
        public static readonly string APP_ID = "appid";
        public static readonly string CERT_ID = "certid";
        public static readonly string REDIRECT_URI = "redirecturi";
        public static readonly string CREDENTIAL_DELIMITER = ":";

        //API request headers
        public static readonly string HEADER_AUTHORIZATION = "Authorization";
        public static readonly string HEADER_PREFIX_BASIC = "Basic ";
        public static readonly string HEADER_CONTENT_TYPE = "application/x-www-form-urlencoded";

        //API request payload
        public static readonly string PAYLOAD_GRANT_TYPE = "grant_type";
        public static readonly string PAYLOAD_CLIENT_ID = "client_id";
        public static readonly string PAYLOAD_RESPONSE_TYPE = "response_type";
        public static readonly string PAYLOAD_REDIRECT_URI = "redirect_uri";
        public static readonly string PAYLOAD_SCOPE = "scope";
        public static readonly string PAYLOAD_STATE = "state";
        public static readonly string PAYLOAD_CODE = "code";
        public static readonly string PAYLOAD_REFRESH_TOKEN = "refresh_token";
        public static readonly string PAYLOAD_VALUE_CLIENT_CREDENTIALS = "client_credentials";
        public static readonly string PAYLOAD_VALUE_CODE = "code";
        public static readonly string PAYLOAD_VALUE_AUTHORIZATION_CODE = "authorization_code";
        public static readonly string PAYLOAD_VALUE_REFRESH_TOKEN = "refresh_token";
        public static readonly string PAYLOAD_PARAM_DELIMITER = "&";
        public static readonly string PAYLOAD_VALUE_DELIMITER = "=";

    }
}