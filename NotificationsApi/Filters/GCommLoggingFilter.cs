using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace Walmart.Connector.API.Filters
{
    public class GCommLoggingFilter : IActionFilter
    {
        private readonly ILogger Logger;
        public GCommLoggingFilter(ILogger<GCommLoggingFilter> logger)
        {
            Logger = logger;
        }
        public void OnActionExecuted(ActionExecutedContext context)
        {
            Logger.LogInformation($"Invoked {context.ActionDescriptor.DisplayName}");

            if (context.Exception is Exception exception)
            {
                context.Result = new ObjectResult(exception.Message)
                {
                    StatusCode = 500,
                };
                context.ExceptionHandled = true;
            }
        }

        public void OnActionExecuting(ActionExecutingContext context)
        {
            Logger.LogInformation($"Invoking {context.ActionDescriptor.DisplayName} with {string.Join(';', context.ActionArguments.Select(t => string.Concat(t.Key, "=", t.Value)))}");
        }
    }
}
