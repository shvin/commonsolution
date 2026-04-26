using CS.Base.Interfaces.SaaS;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace CS.Security.Middleware
{
    public class TenantResolutionMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantResolutionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, ITenantAccessContext tenantContext, IUserService userService, IMemoryCache cache)
        {
            if (!context.User.Identity?.IsAuthenticated ?? true)
            {
                await _next(context);
                return;
            }

            var sub = context.User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(sub))
            {
                context.Response.StatusCode = 401;
                return;
            }

            var cacheKey = $"tenant_user_{sub}";

            if (!cache.TryGetValue(cacheKey, out UserDto? user))
            {
                var result = await userService.GetUserAsync(sub);
                if (!result.Success || result.Data == null)
                {
                    context.Response.StatusCode = 403;
                    return;
                }

                user = result.Data;

                if (!user.IsActive)
                {
                    context.Response.StatusCode = 403;
                    return;
                }

                cache.Set(cacheKey, user, TimeSpan.FromMinutes(5));
            }

            tenantContext.Set(user.TenantId, user.Id, user.RoleId, user.Email);

            await _next(context);
        }
    }
}
