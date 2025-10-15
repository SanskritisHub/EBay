using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using GComm.EBay.NotificationApi.Dtos;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Newtonsoft.Json;

namespace GComm.EBay.NotificationsApi.Services.Background
{
    public class SendDeletionDataToFMService : IHostedService, IDisposable
    {
        private readonly ILogger<SendDeletionDataToFMService> Logger;
        private readonly IConfiguration Configuration;
        private Timer Timer;
        private HttpClient HttpClient;

        public SendDeletionDataToFMService(ILogger<SendDeletionDataToFMService> logger, IConfiguration configuration)
        {
            Logger = logger;
            Configuration = configuration;
        }

        public void Dispose()
        {
            Timer?.Dispose();
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            Logger.LogInformation($"Entering {nameof(StartAsync)} on {nameof(SendDeletionDataToFMService)}");
#if DEBUG
            Timer = new Timer(TimerCallback, null, TimeSpan.Zero, TimeSpan.FromMinutes(20));
#else
            Timer = new Timer(TimerCallback, null, TimeSpan.Zero, TimeSpan.FromMinutes(60));
#endif
            Logger.LogInformation($"Exiting {nameof(StartAsync)} on {nameof(SendDeletionDataToFMService)}");
            return Task.CompletedTask;
        }

        private void TimerCallback(object state)
        {
            Logger.LogInformation($"Timer Invoked for Service {nameof(SendDeletionDataToFMService)}");
            _ = SendDeletionData(state);
        }

        private async Task SendDeletionData(object state)
        {
            try
            {
                Logger.LogInformation($"Entering Background Service method {nameof(SendDeletionData)}");
                if (!Directory.Exists(Configuration["NotificationFolder"]))
                {
                    Directory.CreateDirectory(Configuration["NotificationFolder"]);
                }
                Logger.LogInformation($"Getting files in method {nameof(SendDeletionData)} from {Configuration["NotificationFolder"]} folder");
                var files = Directory.GetFiles(Configuration["NotificationFolder"]);
                if (files != null && files.Any())
                {
                    Logger.LogInformation($"Files found, total files to be processed {files.Length}");
                    var fileBeingProcessed = string.Empty;
                    var ebayToken = string.Empty;
                    foreach (var file in files)
                    {
                        Logger.LogInformation($"Reading file {file}");
                        fileBeingProcessed = string.Empty;
                        ebayToken = string.Empty;
                        var data = File.ReadAllText(file);
                        Message message = JsonConvert.DeserializeObject<Message>(data);
                        if (message?.Notification?.NotificationData?.eiasToken != null)
                        {
                            var eiasToken = message.Notification.NotificationData.eiasToken;

                            if (eiasToken != null && !string.IsNullOrWhiteSpace(eiasToken.ToString()))
                            {
                                ebayToken = eiasToken.ToString();
                                fileBeingProcessed = file;
                                Logger.LogInformation($"Processing file {file}");
                                break;
                            }
                        }
                        else
                        {
                            Logger.LogWarning($"Invalid data found in file {file}");
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(fileBeingProcessed) && !string.IsNullOrWhiteSpace(ebayToken))
                    {
                        Logger.LogInformation("Reading configuration for FMBaseUrls");
                        var urlString = Configuration["FMBaseUrls"];
                        if (!string.IsNullOrWhiteSpace(urlString))
                        {
                            var urls = urlString.Split(',', StringSplitOptions.RemoveEmptyEntries);
                            FileInfo fileInfo = new FileInfo(fileBeingProcessed);
                            Logger.LogInformation($"Renaming file {fileBeingProcessed}, adding .processing suffix");
                            fileInfo.MoveTo($"{fileInfo.FullName}.processing");
                            foreach (var url in urls)
                            {
                                Logger.LogInformation($"Invoking {url}'s EBayAcctDelete endpoint with token {ebayToken}");
                                await InvokeFM(url, ebayToken);
                                Logger.LogInformation($"Invoked {url}'s EBayAcctDelete endpoint with token {ebayToken}");
                            }
                            if (!Directory.Exists($"{Configuration["NotificationFolder"]}/archive"))
                            {
                                Directory.CreateDirectory($"{Configuration["NotificationFolder"]}/archive");
                            }
                            Logger.LogInformation($"Moving file {fileBeingProcessed} to archive folder post processing");
                            fileInfo.MoveTo($"{Configuration["NotificationFolder"]}/archive/{fileInfo.Name.Replace(".processing", string.Empty)}");
                        }
                        else
                        {
                            Logger.LogWarning($"Invalid Configuration for Configuration Key FMBaseURLs");
                        }
                    }
                }
                else
                {
                    Logger.LogInformation($"No files found in folder {Configuration["NotificationFolder"]}, exiting Timer callback");
                }
            }
            catch(Exception ex)
            { 
                Logger.LogError(ex, $"Error occured in method {nameof(SendDeletionData)}");
            }
            
            async Task InvokeFM(string fmBaseUrl, string token)
            {
                HttpClient = new HttpClient
                {
                    Timeout = TimeSpan.FromSeconds(15)
                };
                try
                {
                    HttpClient.BaseAddress = new Uri(fmBaseUrl);
                    HttpClient.DefaultRequestHeaders.Remove("Authorization");
                    HttpClient.DefaultRequestHeaders.Add("Authorization", Configuration["FMSecurityToken"]);
                    StringContent stringContent = new StringContent($"{{\"ebay_token\":\"{token}\"}}");
                    var resp = await HttpClient.PostAsync("/ebayacctdelete/delete", stringContent);
                }
                catch (Exception excp)
                {
                    Logger.LogError(excp, $"Error occured in method SendDeletionData.InvokeFM");
                }
                finally
                {
                    HttpClient?.CancelPendingRequests();
                    HttpClient?.Dispose();
                }
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            Logger.LogInformation($"Entering {nameof(StopAsync)} on {nameof(SendDeletionDataToFMService)}");
            Timer?.Change(Timeout.Infinite, 0);
            Logger.LogInformation($"Exiting {nameof(StopAsync)} on {nameof(SendDeletionDataToFMService)}");
            return Task.CompletedTask;
        }
    }
}