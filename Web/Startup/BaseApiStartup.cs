using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Serilog;
using System;
using System.Reflection;

namespace GComm.Core.Web
{
    public class BaseApiStartup : BaseStartup
    {
        public BaseApiStartup(IConfiguration configuration)
            : base(configuration)
        {
        }

        public override void ConfigureServices(IServiceCollection services)
        {
            base.ConfigureServices(services);
            services.AddSwaggerGen(c =>
            {
                c.CustomSchemaIds(x => x.FullName);
                c.SwaggerDoc("v1", new OpenApiInfo { Title = Assembly.GetEntryAssembly().GetName().Name, Version = "v1" });
            });
        }

        virtual protected void SetupAuthn(IApplicationBuilder app)
        {

        }

        public override void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            string swaggerURL = !string.IsNullOrWhiteSpace(BaseProgram.AppConfiguration["SwaggerURL"]) ? BaseProgram.AppConfiguration["SwaggerURL"] : "/swagger/v1/swagger.json";
            base.Configure(app, env);
            app.UseSwagger();
            app.UseSwaggerUI(s =>
            {
                s.SwaggerEndpoint(swaggerURL, "v1");
                s.RoutePrefix = string.Empty;
            });
            SetupAuthn(app);

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
