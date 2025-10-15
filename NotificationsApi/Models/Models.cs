using System;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationsApi.Models
{
    public class Tenant
    {
        public string TenantId { get; set; }
        public string SecretKey { get; set; }
        public string APIKey { get; set; }
        public string Domain { get; set; }
    }

    public class OAuthEnvironment
    {
        public static readonly OAuthEnvironment PRODUCTION = new OAuthEnvironment("api.ebay.com","https://auth.ebay.com/oauth2/authorize", "https://api.ebay.com/identity/v1/oauth2/token");
        public static readonly OAuthEnvironment SANDBOX = new OAuthEnvironment("api.sandbox.ebay.com", "https://auth.sandbox.ebay.com/oauth2/authorize", "https://api.sandbox.ebay.com/identity/v1/oauth2/token");

        private OAuthEnvironment(string configIdentifier, string webEndpoint, string apiEndpoint)
        {
            ConfigIdentifier = configIdentifier;
            WebEndpoint = webEndpoint;
            ApiEndpoint = apiEndpoint;
        }

        public string ConfigIdentifier { get; }

        public string PartnerId { get; internal set; }
        
        public string WebEndpoint { get; }

        public string ApiEndpoint { get; }

        public static OAuthEnvironment LookupByConfigIdentifier(string configIdentifier, string partnerId)
        {
            if (configIdentifier.StartsWith(PRODUCTION.ConfigIdentifier))
            {
                return PRODUCTION;
            }
            else if (configIdentifier.StartsWith(SANDBOX.ConfigIdentifier))
            {
                return SANDBOX;
            }
            return null;
        }
    }

    public class OAuthResponse
    {
        public OAuthToken AccessToken { get; set; }
        public OAuthToken RefreshToken { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class OAuthToken
    {
        public string Token { get; set; }
        public DateTime ExpiresOn { get; set; }
        public TokenType TokenType { get; set; }
    }

    public enum TokenType
    {
        USER,
        APPLICATION
    }

    public class EBayTokenCacheModel
    {
        public OAuthResponse OAuthResponse { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    public class OAuthApiResponse
    {
        [JsonProperty(PropertyName = "access_token")]
        public string AccessToken { get; set; }

        [JsonProperty(PropertyName = "expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty(PropertyName = "refresh_token")]
        public string RefreshToken { get; set; }

        [JsonProperty(PropertyName = "refresh_token_expires_in")]
        public int RefreshTokenExpiresIn { get; set; }

        [JsonProperty(PropertyName = "token_type")]
        public string TokenType { get; set; }

        [JsonProperty(PropertyName = "errorMessage")]
        public string ErrorMessage { get; set; }
    }
}
