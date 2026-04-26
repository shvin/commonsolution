using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.UserMgmt
{
    using System.Text.Json.Serialization;

    public class UserDto
    {
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = default!;

        [JsonPropertyName("email")]
        public string? Email { get; set; }

        [JsonPropertyName("given_name")]
        public string? GivenName { get; set; }

        [JsonPropertyName("family_name")]
        public string? FamilyName { get; set; }

        [JsonPropertyName("nickname")]
        public string? Nickname { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("email_verified")]
        public bool? EmailVerified { get; set; }

        [JsonPropertyName("updated_at")]
        public string? UpdatedAt { get; set; }

        [JsonPropertyName("last_login")]
        public string? LastLogin { get; set; }

        [JsonPropertyName("logins_count")]
        public int? LoginsCount { get; set; }

        [JsonPropertyName("picture")]
        public string? Picture { get; set; }

        [JsonPropertyName("created_at")]
        public string? CreatedAt { get; set; }
        public string TenantId { get; set; } = string.Empty;
        public string SaaSTenantId { get; set; } = string.Empty;
    }
}
