using GComm.Core.Utils;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace GComm.Core.Web
{
    public class BaseProgram
    {

        public static IConfiguration LoggingConfiguration { get; } = new ConfigurationBuilder()
        .AddJsonFile("serilog.config.json", optional: true, reloadOnChange: true)
        .AddJsonFile($"serilog.config.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .AddEnvironmentVariables()
        .Build();

        public static IConfiguration AppConfiguration { get; } = new ConfigurationBuilder()
           .SetBasePath(Directory.GetCurrentDirectory())
           .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
           .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
           .AddEnvironmentVariables()
           .Build();

        protected static int BaseInit<T>(string[] args) where T : BaseStartup
        {
            try
            {
                Serilog.Debugging.SelfLog.Enable(msg => Debug.WriteLine(msg));

                Log.Logger = new LoggerConfiguration()
                    .ReadFrom.Configuration(LoggingConfiguration)
                    .Enrich.WithProperty("Application", Assembly.GetExecutingAssembly().GetName().Name)
                    .Enrich.FromLogContext()
                    .WriteTo.Debug()
                    .WriteTo.Console()
                    .CreateLogger();

                Log.Information("Starting the application");
                CreateWebHostBuilder<T>(args).Build().Run();
                return 0;
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Host terminated unexpectedly");
                return 1;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        protected static IWebHostBuilder CreateWebHostBuilder<T>(string[] args) where T : BaseStartup =>
            WebHost.CreateDefaultBuilder(args).ConfigureServices((context, services) =>
            {
                services.Configure<KestrelServerOptions>(
                    context.Configuration.GetSection("Kestrel"));
            })
            .UseStartup<T>()
            .UseIISIntegration()
            .UseConfiguration(AppConfiguration)
            .UseSerilog()
            .CaptureStartupErrors(true);
            
    }
}