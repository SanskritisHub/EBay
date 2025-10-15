using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GComm.EBay.NotificationApi
{
    public class Policies
    {
        public const string GCommInternal = nameof(GCommInternal);
        public const string User = nameof(User);
        public static AuthorizationPolicy InternalPolicy()
        {
            return new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole(GCommInternal).Build();
        }

        public static AuthorizationPolicy UserPolicy()
        {
            return new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole(User).Build();
        }
    }
}
