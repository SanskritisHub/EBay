using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

using GComm.EBay.NotificationApi.Dtos;
using GComm.EBay.NotificationsApi;
using GComm.EBay.NotificationsApi.Models;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Newtonsoft.Json;

using Org.BouncyCastle.Security;

using YamlDotNet.RepresentationModel;

namespace GComm.EBay.NotificationApi.Services
{
    public class EBayApiService : IEBayApiService
    {
        private static readonly Dictionary<string, PublicKey> cache = new Dictionary<string, PublicKey>();
        private readonly ILogger<EBayApiService> Logger;
        private readonly HttpClient HttpClient;
        private readonly IConfiguration Config;

        public EBayApiService(ILogger<EBayApiService> logger, HttpClient httpClient, IConfiguration configuration)
        {
            Logger = logger;
            HttpClient = httpClient;
            Config = configuration;
        }

        public ChallengeApiResponse GetChallengeResponse(string challengeCode)
        {
            var token = Program.AppConfiguration["Token"];
            var endPointUri = Program.AppConfiguration["EndPointUri"];
            IncrementalHash sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            sha256.AppendData(Encoding.UTF8.GetBytes(challengeCode));
            sha256.AppendData(Encoding.UTF8.GetBytes(token));
            sha256.AppendData(Encoding.UTF8.GetBytes(endPointUri));
            byte[] bytes = sha256.GetHashAndReset();
            var hashedString = BitConverter.ToString(bytes).Replace("-", string.Empty).ToLower();
            return new ChallengeApiResponse(hashedString);
        }

        public bool Validate(Message message, string signatureHeader)
        {
            try
            {
                string jsonString = DecodeBase64(signatureHeader);
                EBaySignature eBaySignature = JsonConvert.DeserializeObject<EBaySignature>(jsonString);
                var publicKey = GetPublicKey(eBaySignature.KeyId);
                var plainTextBytes = Encoding.UTF8.GetBytes(GetJSONString(message));
                var pk = PublicKeyFactory.CreateKey(Convert.FromBase64String(GetRawKey(publicKey.Key)));
                var verifier = SignerUtilities.GetSigner(string.Format(Constants.Algorithm, publicKey.Digest, publicKey.Algorithm));
                verifier.Init(false, pk);
                verifier.BlockUpdate(plainTextBytes, 0, plainTextBytes.Length);
                var result = verifier.VerifySignature(Convert.FromBase64String(eBaySignature.Signature));
                if (!result)
                {
                    Logger.LogError($"Signature mismatch for payload:{GetJSONString(message)}: with signature:{signatureHeader}");
                }
                return result;
            }
            catch (Exception ex)
            {
                Logger.LogError($"Exception in Notification message validation for payload:{GetJSONString(message)}: with signature:{signatureHeader}, Exception {ex}");
                return false;
            }
        }

        public bool SaveNotification(Message message)
        {
            try
            {
                Logger.LogInformation($"Saving Notification message for Notification Id {message?.Notification?.NotificationId}, Notification Data {GetJSONString(message)}");
                var notificationFileName = $"{message?.Notification?.NotificationId}_{message?.Notification.EventDate}";
                var baseFolder = Config["NotificationFolder"];
                DirectoryInfo directoryInfo = new DirectoryInfo(baseFolder);
                if (!directoryInfo.Exists)
                {
                    Logger.LogInformation($"Creating Directory {directoryInfo.FullName}");
                    directoryInfo.Create();
                }
                var filePath = Path.Combine(directoryInfo.FullName, notificationFileName);
                Logger.LogInformation($"Writing Notification {message?.Notification?.NotificationId} to file  {filePath}");
                File.WriteAllText(filePath, JsonConvert.SerializeObject(message));
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogError("Error in saving Notification", ex.ToString());
                return false;
            }
        }
        private PublicKey GetPublicKey(string keyId)
        {
            PublicKey publicKey = null;
            if (cache.ContainsKey(keyId))
            {
                return cache[keyId];
            }
            try
            {
                publicKey = GetPublicKeyInternal(keyId);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            cache.Add(keyId, publicKey);
            return publicKey;
        }

        private string GetJSONString(Message message)
        {
            JsonSerializerOptions options = new JsonSerializerOptions();
            options.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
            return System.Text.Json.JsonSerializer.Serialize(message, options);
        }

        private string GetRawKey(string key)
        {
            var regex = new Regex(Constants.KeyPattern);
            var match = regex.Match(key);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
            return key;
        }

        private string DecodeBase64(string value)
        {
            var valueBytes = Convert.FromBase64String(value);
            return Encoding.UTF8.GetString(valueBytes);
        }

        private PublicKey GetPublicKeyInternal(string keyId)
        {
            try
            {
                var env = Config["Environment"];
                var baseURL = Constants.GetEndPoints(env);
                var token = FetchTokenInternal(env);
                HttpClient.DefaultRequestHeaders.Add(Constants.Authorization, token);
                var resp = HttpClient.GetAsync($"{baseURL}{keyId}").ConfigureAwait(false).GetAwaiter().GetResult();
                if (resp.IsSuccessStatusCode)
                {
                    var respJson = resp.Content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult();
                    return JsonConvert.DeserializeObject<PublicKey>(respJson);
                }
            }
            catch (Exception ex)
            {
                var message = $"Public Key retrieval failed with: {ex.Message}";
                Logger.LogError(message, ex.ToString());
            }
            return default;
        }

        private string FetchTokenInternal(string environment)
        {
            var oAuthEnv = (environment != null && environment.Equals(Constants.Sandbox))
                ? OAuthEnvironment.SANDBOX : OAuthEnvironment.PRODUCTION;
            try
            {
                OAuthResponse oAuthResponse = GetApplicationToken(oAuthEnv, Constants.scopes);
                return $"{Constants.Bearer}{oAuthResponse.AccessToken.Token}";
            }
            catch (Exception ex)
            {
                var message = $"Fetch application token failed with: {ex.Message}";
                Logger.LogError(message);
            }
            return default;
        }

        private static EBayTokenCache appTokenCache = new EBayTokenCache();

        private class EBayTokenCache
        {
            private Dictionary<string, EBayTokenCacheModel> envAppTokenCache = new Dictionary<string, EBayTokenCacheModel>();

            public void UpdateValue(OAuthEnvironment environment, OAuthResponse oAuthResponse, DateTime expiresAt)
            {
                EBayTokenCacheModel appTokenCacheModel = new EBayTokenCacheModel
                {
                    OAuthResponse = oAuthResponse,
                    ExpiresAt = expiresAt.Subtract(new TimeSpan(0, 5, 0))
                };

                if (envAppTokenCache.ContainsKey(environment.ConfigIdentifier))
                {
                    envAppTokenCache.Remove(environment.ConfigIdentifier);
                }

                envAppTokenCache.Add(environment.ConfigIdentifier, appTokenCacheModel);
            }

            public OAuthResponse GetValue(OAuthEnvironment environment)
            {
                EBayTokenCacheModel appTokenCacheModel = this.envAppTokenCache.TryGetValue(environment.ConfigIdentifier, out EBayTokenCacheModel value) ? value : null;

                if (appTokenCacheModel != null)
                {
                    if ((appTokenCacheModel.OAuthResponse != null && appTokenCacheModel.OAuthResponse.ErrorMessage != null)
                        || (DateTime.Now.CompareTo(appTokenCacheModel.ExpiresAt) < 0))
                        return appTokenCacheModel.OAuthResponse;
                }
                //Since the value is expired, return null
                return null;
            }
        }

        public OAuthResponse GetApplicationToken(OAuthEnvironment environment, List<string> scopes)
        {
            ValidateEnvironmentAndScopes(environment, scopes);
            OAuthResponse oAuthResponse = null;

            if (appTokenCache != null)
            {
                oAuthResponse = appTokenCache.GetValue(environment);
                if (oAuthResponse != null && oAuthResponse.AccessToken != null && oAuthResponse.AccessToken.Token != null)
                {
                    Logger.LogInformation($"Returning token from cache for {environment.ConfigIdentifier}");
                    return oAuthResponse;
                }
            }

            //App token not in cache, fetch it and set into cache
            string formattedScopes = FormatScopesForRequest(scopes);

            Dictionary<string, string> payloadParams = new Dictionary<string, string>
            {
                { Constants.PAYLOAD_GRANT_TYPE, Constants.PAYLOAD_VALUE_CLIENT_CREDENTIALS },
                {Constants.PAYLOAD_SCOPE, formattedScopes}
            };
            var requestContent = CreateRequestPayload(payloadParams);

            oAuthResponse = FetchToken(environment, requestContent, TokenType.APPLICATION);
            if (oAuthResponse != null && oAuthResponse.AccessToken != null)
            {
                appTokenCache.UpdateValue(environment, oAuthResponse, oAuthResponse.AccessToken.ExpiresOn);
            }

            return oAuthResponse;
        }

        public string GenerateUserAuthorizationUrl(OAuthEnvironment environment, List<string> scopes, string state)
        {
            ValidateEnvironmentAndScopes(environment, scopes);

            CredentialUtil.Credentials credentials = GetCredentials(environment);

            string formattedScopes = FormatScopesForRequest(scopes);

            StringBuilder sb = new StringBuilder();
            sb.Append(environment.WebEndpoint).Append("?");

            var queryParams = new Dictionary<string, string>
            {
                { Constants.PAYLOAD_CLIENT_ID, credentials.Get(CredentialType.APP_ID) },
                {Constants.PAYLOAD_RESPONSE_TYPE, Constants.PAYLOAD_VALUE_CODE},
                {Constants.PAYLOAD_REDIRECT_URI, credentials.Get(CredentialType.REDIRECT_URI)},
                {Constants.PAYLOAD_SCOPE, formattedScopes}
            };

            if (state != null)
            {
                queryParams.Add(Constants.PAYLOAD_STATE, state);
            }

            sb.Append(CreateRequestPayload(queryParams));

            Logger.LogDebug($"Authorization url {sb}");
            return sb.ToString();
        }

        public OAuthResponse ExchangeCodeForAccessToken(OAuthEnvironment environment, string code)
        {
            ValidateInput("Environment", environment);
            ValidateInput("Code", code);

            CredentialUtil.Credentials credentials = GetCredentials(environment);

            Dictionary<string, string> payloadParams = new Dictionary<string, string>
            {
                { Constants.PAYLOAD_GRANT_TYPE, Constants.PAYLOAD_VALUE_AUTHORIZATION_CODE },
                {Constants.PAYLOAD_REDIRECT_URI, credentials.Get(CredentialType.REDIRECT_URI)},
                {Constants.PAYLOAD_CODE, code}
            };
            var requestPayload = CreateRequestPayload(payloadParams);

            OAuthResponse oAuthResponse = FetchToken(environment, requestPayload, TokenType.USER);
            return oAuthResponse;
        }

        public OAuthResponse GetAccessToken(OAuthEnvironment environment, string refreshToken, List<string> scopes)
        {
            ValidateEnvironmentAndScopes(environment, scopes);
            ValidateInput("RefreshToken", refreshToken);

            CredentialUtil.Credentials credentials = GetCredentials(environment);

            string formattedScopes = FormatScopesForRequest(scopes);

            var payloadParams = new Dictionary<string, string>
            {
                { Constants.PAYLOAD_GRANT_TYPE, Constants.PAYLOAD_VALUE_REFRESH_TOKEN },
                {Constants.PAYLOAD_REFRESH_TOKEN, refreshToken},
                {Constants.PAYLOAD_SCOPE, formattedScopes}
            };
            var requestPayload = CreateRequestPayload(payloadParams);

            OAuthResponse oAuthResponse = FetchToken(environment, requestPayload, TokenType.USER);
            return oAuthResponse;
        }

        private void ValidateEnvironmentAndScopes(OAuthEnvironment environment, List<string> scopes)
        {
            ValidateInput("Environment", environment);
            ValidateScopes(scopes);
        }

        private void ValidateInput(string key, Object value)
        {
            if (value == null)
            {
                throw new ArgumentException($"{key} can't be null");
            }
        }

        private void ValidateScopes(List<string> scopes)
        {
            if (scopes == null || scopes.Count == 0)
            {
                throw new ArgumentException("Scopes can't be null/empty");
            }
        }

        private OAuthResponse FetchToken(OAuthEnvironment environment, HttpContent requestPayload, TokenType tokenType)
        {
            //Get credentials
            CredentialUtil.Credentials credentials = GetCredentials(environment);

            var response = HttpClient.PostAsync(environment.ApiEndpoint, requestPayload).ConfigureAwait(false).GetAwaiter().GetResult();

            //Parse response
            OAuthResponse oAuthResponse = HandleApiResponse(response, tokenType);

            return oAuthResponse;
        }


        private CredentialUtil.Credentials GetCredentials(OAuthEnvironment environment)
        {
            CredentialUtil.Credentials credentials = CredentialUtil.GetCredentials(environment);
            if (credentials == null)
            {
                throw new ArgumentException($"Credentials have not been loaded for {environment.ConfigIdentifier}");
            }
            return credentials;
        }


        private OAuthResponse HandleApiResponse(HttpResponseMessage response, TokenType tokenType)
        {
            OAuthResponse oAuthResponse = new OAuthResponse();
            if (response.StatusCode != HttpStatusCode.OK)
            {
                oAuthResponse.ErrorMessage = response.Content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult();
                Logger.LogError($"Error in fetching the token. Error:{oAuthResponse.ErrorMessage}");
            }
            else
            {
                OAuthApiResponse apiResponse = JsonConvert.DeserializeObject<OAuthApiResponse>(response.Content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult());

                //Set AccessToken
                OAuthToken accessToken = new OAuthToken
                {
                    Token = apiResponse.AccessToken,
                    ExpiresOn = DateTime.Now.Add(new TimeSpan(0, 0, apiResponse.ExpiresIn)),
                    TokenType = tokenType
                };
                oAuthResponse.AccessToken = accessToken;

                //Set Refresh Token
                if (apiResponse.RefreshToken != null)
                {
                    OAuthToken refreshToken = new OAuthToken
                    {
                        Token = apiResponse.RefreshToken,
                        ExpiresOn = DateTime.Now.Add(new TimeSpan(0, 0, apiResponse.RefreshTokenExpiresIn)),
                    };
                    oAuthResponse.RefreshToken = refreshToken;
                }
            }
            Logger.LogInformation("Fetched the token successfully from API");
            return oAuthResponse;
        }

        public static string FormatScopesForRequest(IList<string> scopes)
        {
            StringBuilder scopesForRequest = new StringBuilder();
            if (scopes == null || scopes.Count == 0)
            {
                return default;
            }

            foreach (string scope in scopes)
            {
                if (scopesForRequest.Length == 0)
                {
                    scopesForRequest.Append(scope);
                }
                else
                {
                    scopesForRequest.AppendFormat("+{0}", scope);
                }
            }
            return scopesForRequest.ToString();
        }

        private static FormUrlEncodedContent CreateRequestPayload(Dictionary<string, string> payloadParams)
        {
            FormUrlEncodedContent content = new FormUrlEncodedContent(payloadParams);
            return content;
        }
    }

    public class CredentialType
    {
        public static readonly CredentialType DEV_ID = new CredentialType(Constants.DEV_ID);
        public static readonly CredentialType APP_ID = new CredentialType(Constants.APP_ID);
        public static readonly CredentialType CERT_ID = new CredentialType(Constants.CERT_ID);
        public static readonly CredentialType REDIRECT_URI = new CredentialType(Constants.REDIRECT_URI);

        private CredentialType(string configIdentifier)
        {
            ConfigIdentifier = configIdentifier;
        }

        public string ConfigIdentifier { get; }

        public static CredentialType LookupByConfigIdentifier(string configIdentifier)
        {
            if (Constants.DEV_ID.Equals(configIdentifier))
            {
                return DEV_ID;
            }
            else if (Constants.APP_ID.Equals(configIdentifier))
            {
                return APP_ID;
            }
            else if (Constants.CERT_ID.Equals(configIdentifier))
            {
                return CERT_ID;
            }
            else if (Constants.REDIRECT_URI.Equals(configIdentifier))
            {
                return REDIRECT_URI;
            }
            return null;
        }

    }

    public class CredentialData
    {
        [JsonProperty(PropertyName = "appid")]
        public string AppId { get; set; }

        [JsonProperty(PropertyName = "certid")]
        public string CertId { get; set; }

        [JsonProperty(PropertyName = "devid")]
        public string DevId { get; set; }

        [JsonProperty(PropertyName = "redirecturi")]
        public string RedirectURI { get; set; }
    }

    public static class CredentialUtil
    {
        public static string CreateAuthorizationHeader(CredentialUtil.Credentials credentials)
        {
            StringBuilder stringBuilder = new StringBuilder();
            stringBuilder.Append(credentials.Get(CredentialType.APP_ID)).Append(Constants.CREDENTIAL_DELIMITER);
            stringBuilder.Append(credentials.Get(CredentialType.CERT_ID));
            var plainTextBytes = Encoding.UTF8.GetBytes(stringBuilder.ToString());
            string encodedText = Convert.ToBase64String(plainTextBytes);
            return string.Concat(Constants.HEADER_PREFIX_BASIC, encodedText);
        }

        static readonly ConcurrentDictionary<string, Credentials> envCredentials = new ConcurrentDictionary<string, Credentials>();

        public class Credentials
        {
            private readonly Dictionary<CredentialType, string> credentialTypeLookup = new Dictionary<CredentialType, string>();

            public Credentials(YamlMappingNode keyValuePairs)
            {
                foreach (var keyValuePair in keyValuePairs.Children)
                {
                    CredentialType credentialType = CredentialType.LookupByConfigIdentifier(keyValuePair.Key.ToString());
                    if (credentialType != null)
                    {
                        credentialTypeLookup.Add(credentialType, keyValuePair.Value.ToString());
                    }
                }
            }

            public string Get(CredentialType credentialType)
            {
                return credentialTypeLookup[credentialType];
            }
        }

        public static void Load(string yamlFile)
        {
            //Stream the input file
            StreamReader streamReader = new StreamReader(yamlFile);
            Load(streamReader);
        }

        public static void Load(StreamReader streamReader)
        {
            YamlStream yaml = new YamlStream();
            yaml.Load(streamReader);

            var rootNode = (YamlMappingNode)yaml.Documents[0].RootNode;
            foreach (var firstLevelNode in rootNode.Children)
            {
                OAuthEnvironment environment = default;
                if (firstLevelNode.Key is YamlScalarNode)
                {
                    environment = OAuthEnvironment.LookupByConfigIdentifier(firstLevelNode.Key.ToString().Split('_').First(), firstLevelNode.Key.ToString().Split('_').Last());
                    if (environment == null)
                    {
                        continue;
                    }
                }

                foreach (var node in firstLevelNode.Value.AllNodes)
                {
                    if (node is YamlMappingNode)
                    {
                        Credentials credentials = new Credentials((YamlMappingNode)node);
                        environment.PartnerId = firstLevelNode.Key.ToString().Split('_').Last();
                        envCredentials[$"{environment.ConfigIdentifier}_{environment.PartnerId}"] = credentials;
                    }
                }
            }
        }

        public static Credentials GetCredentials(OAuthEnvironment environment)
        {
            return envCredentials.TryGetValue($"{environment.ConfigIdentifier}_{environment.PartnerId}", out Credentials credentials) ? credentials : null;
        }
    }
}
