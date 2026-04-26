namespace SignalRClient.Services
{
    public class UserContextService : IUserContextService
    {
        private const string SessionKey = "UserId";
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserContextService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string GetOrCreateUserId()
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session == null)
                throw new InvalidOperationException("Session is not available.");

            var userId = session.GetString(SessionKey);
            if (string.IsNullOrEmpty(userId))
            {
                userId = Guid.NewGuid().ToString();
                session.SetString(SessionKey, userId);
            }

            return userId;
        }
    }
}
