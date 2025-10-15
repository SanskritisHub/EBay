using System.Collections.Generic;

using GComm.Core.Web;
using GComm.EBay.NotificationApi.Services;
using GComm.EBay.NotificationsApi.Services.Background;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

using Walmart.Connector.API.Filters;

namespace GComm.EBay.NotificationsApi
{
    public class Startup : BaseApiStartup
    {
        public const string DateTimeFormatTZulu = "yyyy-MM-ddThh:mm:ssZ";

        public static readonly JsonSerializerSettings DefaultJsonSerializerSettings = new JsonSerializerSettings
        {
            DateTimeZoneHandling = DateTimeZoneHandling.RoundtripKind,
            DateFormatString = DateTimeFormatTZulu,
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Ignore,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            Converters = new List<JsonConverter> { new StringEnumConverter() }
        };
        public Startup(IConfiguration configuration)
            : base(configuration)
        {
        }

        public override void ConfigureServices(IServiceCollection services)
        {
            base.ConfigureServices(services);

            CredentialUtil.Load("ebaycreds.yml");
            services.AddHttpClient();
            services.AddScoped<GCommLoggingFilter>();
            services.AddHttpClient<IEBayApiService, EBayApiService>();
            services.AddMvcCore();
            services.AddControllers(t =>
            {
                t.Filters.Add<GCommLoggingFilter>();
            })
                .AddNewtonsoftJson(t =>
                {
                    t.AllowInputFormatterExceptionMessages = true;
                    t.SerializerSettings.NullValueHandling = DefaultJsonSerializerSettings.NullValueHandling;
                    t.SerializerSettings.DateTimeZoneHandling = DefaultJsonSerializerSettings.DateTimeZoneHandling;
                    t.SerializerSettings.DateFormatString = DefaultJsonSerializerSettings.DateFormatString;
                    t.SerializerSettings.Formatting = DefaultJsonSerializerSettings.Formatting;
                    t.SerializerSettings.NullValueHandling = DefaultJsonSerializerSettings.NullValueHandling;
                    t.SerializerSettings.ReferenceLoopHandling = DefaultJsonSerializerSettings.ReferenceLoopHandling;
                    t.SerializerSettings.Converters = DefaultJsonSerializerSettings.Converters;
                });
            services.AddHostedService<SendDeletionDataToFMService>();

        }
        public override void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            base.Configure(app, env);
        }
    }
}
