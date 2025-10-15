using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System;
using System.Collections.Generic;
using System.Text;

namespace GComm.Core.Web
{
    public class BaseStartup
    {
        public BaseStartup(IConfiguration configuration)
        {
            AppConfiguration = configuration;
        }

        public IConfiguration AppConfiguration { get; }

        public virtual void ConfigureServices(IServiceCollection services)
        {
            Int64.TryParse(BaseProgram.AppConfiguration["MultipartBodyLengthLimit"], out long MultipartBodyLengthLimit);
            services.AddMvcCore().AddFluentValidation()
                .SetCompatibilityVersion(CompatibilityVersion.Version_3_0);
            services.AddSingleton(Log.Logger);
            services.Configure<FormOptions>(x =>
            {
                if(MultipartBodyLengthLimit>0)  x.MultipartBodyLengthLimit= MultipartBodyLengthLimit;
            });
        }
        public virtual void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseSerilogRequestLogging();
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseDatabaseErrorPage();
            }
            else
            {
                app.UseHttpsRedirection();
                app.UseHsts();
            }
            app.UseRouting();
        }
    }
}
