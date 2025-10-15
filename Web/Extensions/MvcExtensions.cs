using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace GComm.Core.Web.Extensions
{
    public static class MvcExtensions
    {
        public static bool AddDataToSession<T>(this HttpContext context, string key, T value)
        {
            if (value != null)
            {
                var prefix = context.Session.Id;
                var dataKey = $"{prefix}__{key}";
                if (typeof(T) == typeof(string))
                {
                    context.Session.SetString(dataKey, value.ToString());
                }
                else
                {
                    context.Session.SetString(dataKey, JsonConvert.SerializeObject(value));
                }
                return true;
            }
            return false;
        }

        public static string GetStringFromSession(this HttpContext context, string key)
        {
            var prefix = context.Session.Id;
            var sessionItemKey = $"{prefix}__{key}";
            if (context.Session.IsAvailable && context.Session.Keys.Contains(sessionItemKey))
            {
                return context.Session.GetString(sessionItemKey);
            }
            return string.Empty;
        }

        public static T GetDataFromSession<T>(this HttpContext context, string key)
        {
            if (!context.Session.IsAvailable)
            {
                return default(T);
            }
            var prefix = context.Session.Id;
            var sessionItemKey = $"{prefix}__{key}";
            if (context.Session.Keys.Contains(sessionItemKey))
            {
                var strData = context.Session.GetString(sessionItemKey);
                return JsonConvert.DeserializeObject<T>(strData);
            }
            return default(T);
        }

        public static bool RemoveDataFromSession(this HttpContext context, string key)
        {
            if (!context.Session.IsAvailable)
            {
                return false;
            }
            var prefix = context.Session.Id;
            var sessionItemKey = $"{prefix}__{key}";
            if (context.Session.Keys.Contains(sessionItemKey))
            {
                context.Session.Remove(sessionItemKey);
                return true;
            }
            return false;
        }
    }
}
