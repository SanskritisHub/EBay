using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text;

namespace GComm.Core.Web
{
    public class BaseMvcStartup : BaseStartup
    {
        public BaseMvcStartup(IConfiguration configuration)
            : base(configuration)
        {
        }

        public override void ConfigureServices(IServiceCollection services)
        {
            base.ConfigureServices(services);
        }

        public override void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            base.Configure(app, env);
        }

        protected void ConfigureSessionServices(IServiceCollection services, string dataProtectionKeyLocation, string sessionDatabaseConnectionString)
        {
            try
            {
                services.AddDataProtection()
                    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyLocation))
                    .SetApplicationName("MFA");

                services.Configure<CookiePolicyOptions>(options =>
                {
                    options.CheckConsentNeeded = context => false;
                    options.MinimumSameSitePolicy = SameSiteMode.None;

#if DEBUG
                    options.Secure = CookieSecurePolicy.None;
#else
                options.Secure = CookieSecurePolicy.Always;
#endif
                });

                var expirationInDays = 90;
                if (!int.TryParse(BaseProgram.AppConfiguration["CookieLifeTimeInDays"], out expirationInDays))
                {
                    expirationInDays = 90;
                }
                var defaultExpirationTimespan = TimeSpan.FromDays(expirationInDays);
                var appCookieName = "app.gcommerceinc.com";
                var sessionCookieName = "session.gcommerceinc.com";
                services.ConfigureApplicationCookie(options =>
                {
                    options.Cookie.Name = appCookieName;
                    options.Cookie.HttpOnly = true;
                    options.SlidingExpiration = false;
                    options.Cookie.Expiration = defaultExpirationTimespan;
                    options.Cookie.MaxAge = defaultExpirationTimespan;
                });

                services.AddDistributedSqlServerCache(o =>
                {
                    o.ConnectionString = sessionDatabaseConnectionString;
                    o.SchemaName = BaseProgram.AppConfiguration["SessionTableSchemaName"];
                    o.TableName = BaseProgram.AppConfiguration["SessionTableName"];
                });

                services.AddSession(options =>
                {
                    options.IdleTimeout = defaultExpirationTimespan;
                    options.Cookie.MaxAge = defaultExpirationTimespan;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.IsEssential = true;
                    options.Cookie.Name = sessionCookieName;
#if DEBUG
                    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
#else
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
#endif
                });
            }
            catch
            {

            }
        }
    }
}
