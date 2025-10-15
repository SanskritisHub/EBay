using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Linq;
using GComm.Core.Web.Extensions;
using System.IO;

namespace GComm.Core.Web
{
    public class BaseMvcController : Controller
    {
        protected readonly ILogger Logger;
        public BaseMvcController(ILogger logger)
        {
            Logger = logger;
        }
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // Do whatever here...
            if (GetStringFromSession("UserName") == null && !HttpContext.Request.Path.ToString().ToLower().Contains("login"))
            {
                filterContext.Result = new RedirectResult("~/Home/Login");
                return;
            }

        }
        protected bool AddDataToSession<T>(string key, T value)
        {
            return HttpContext.AddDataToSession(key, value);
        }

        protected string GetStringFromSession(string key)
        {
            return HttpContext.GetStringFromSession(key);
        }

        protected T GetDataFromSession<T>(string key)
        {
            return HttpContext.GetDataFromSession<T>(key);
        }

        protected bool RemoveDataFromSession(string key)
        {
            return HttpContext.RemoveDataFromSession(key);
        }


        public async Task<Stream> CallFileDownloadAPI(IHttpClientFactory httpClientFactory, string baseURL, Object dataObj, string controllerName, string ActionName)
        {
            string apiMethod = $"{controllerName}/{ActionName}";
            HttpClient contactClient = httpClientFactory.CreateClient();
            contactClient.BaseAddress = new Uri(baseURL);
                       
            string content = string.Empty;
            if (dataObj != null)
            {
                content = JsonConvert.SerializeObject(dataObj);
            }

            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
                RequestUri =new Uri(new Uri(baseURL),apiMethod),
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            };

            HttpResponseMessage postResponse =  await contactClient.SendAsync(request,HttpCompletionOption.ResponseHeadersRead) ;
            return await postResponse.Content.ReadAsStreamAsync();  
           

        }



        // In get api all parameter in url
        public async Task<JsonResult> CallAPI(IHttpClientFactory httpClientFactory, string baseURL, Object dataObj, string controllerName, string ActionName, bool isPost)
        {
            string apiMethod = $"{controllerName}/{ActionName}";
            HttpClient contactClient = httpClientFactory.CreateClient();
            contactClient.BaseAddress = new Uri(baseURL);
            HttpContent htmlContent = null;
            if (dataObj != null)
            {
                string content = JsonConvert.SerializeObject(dataObj);
                htmlContent = new StringContent(content, Encoding.UTF8, "application/json");
            }
            HttpResponseMessage postResponse = isPost ? await contactClient.PostAsync(apiMethod, htmlContent) : await contactClient.GetAsync(apiMethod);
            postResponse.EnsureSuccessStatusCode();
            string result = await postResponse.Content.ReadAsStringAsync();
            return Json(result);
        }
        public async Task<JsonResult> CallAPI(IHttpClientFactory httpClientFactory, string baseURL, string query, string controllerName, string ActionName)
        {
            string apiMethod = $"{controllerName}/{ActionName}?{query}";
            HttpClient contactClient = httpClientFactory.CreateClient();
            contactClient.BaseAddress = new Uri(baseURL);
            HttpResponseMessage postResponse = await contactClient.GetAsync(apiMethod);
            postResponse.EnsureSuccessStatusCode();
            string result = await postResponse.Content.ReadAsStringAsync();
            return Json(result);
        }
      
    }
}
