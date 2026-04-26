namespace CS.Base.Domain
{
    public class AuthenticatedUserInfo
    {
        public string UserId { get; set; }         // Auth0: sub | Azure AD: sub
        public string Email { get; set; }
        public string TenantId { get; set; }       // Azure AD: tid | Auth0: org_id or custom
        public string Name { get; set; }
        public string SaaSTenantId { get; set; } = string.Empty;
    }
}
