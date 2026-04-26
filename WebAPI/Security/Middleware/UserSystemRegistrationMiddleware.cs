using System.Security.Claims;

namespace CS.WebAPI.Security.Middleware
{
    /* 
     * This middleware: 
     * ✅ Registers users in the database on first login
     * ✅ Registers external systems on first API call
     */
    public class UserSystemRegistrationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IServiceScopeFactory _scopeFactory;

        public UserSystemRegistrationMiddleware(RequestDelegate next, IServiceScopeFactory scopeFactory)
        {
            _next = next;
            _scopeFactory = scopeFactory;
        }

        public async Task Invoke(HttpContext context)
        {
            using var scope = _scopeFactory.CreateScope();
            /*var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userEmail = context.User.FindFirst(ClaimTypes.Email)?.Value;
            var systemClientId = context.User.FindFirst("azp")?.Value;
            if (!string.IsNullOrEmpty(userEmail) && !dbContext.Users.Any(u => u.Email == userEmail))
            {
                dbContext.Users.Add(new User { Email = userEmail, CreatedAt = DateTime.UtcNow });
                await dbContext.SaveChangesAsync();
            }
            if (!string.IsNullOrEmpty(systemClientId) && !dbContext.Systems.Any(s => s.ClientId == syste
            {
                dbContext.Systems.Add(new SystemEntity
                {
                    ClientId = systemClientId,
                    CreatedAt = DateTime
                await dbContext.SaveChangesAsync();
                }
               
                await _next(context);
            }*/
        }
    }
}
