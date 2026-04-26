using Microsoft.Extensions.Logging;

namespace CS.WebAPI.Security.Middleware
{
    /* 🔹 Middleware for IP Whitelisting
     * Prevent unauthorized systems from calling your API by only allowing requests from 
     * known IP addresses.
     * ✅ Implementation 
     * Maintain a list of allowed IPs in a configuration file or database.
     * Reject requests from non-whitelisted IPs.
     */
    public class IpWhitelistMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;
        private readonly ILogger<IpWhitelistMiddleware> _logger;
        public IpWhitelistMiddleware(
            RequestDelegate next, IConfiguration configuration, 
            ILogger<IpWhitelistMiddleware> logger)
        {
            _next = next;
            _configuration = configuration;
            _logger = logger;
        }
        public async Task Invoke(HttpContext context)
        {
            var allowedIps = _configuration.GetSection("AllowedIPs").Get<List<string>>();
            var remoteIp = context.Connection.RemoteIpAddress?.ToString();
            if (remoteIp != null && allowedIps.Contains(remoteIp))
            {
                await _next(context);
            }
            else
            {
                _logger.LogWarning($"Unauthorized IP attempt: {remoteIp}");
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Forbidden: Your IP is not whitelisted.");
            }
        }
    }
}
