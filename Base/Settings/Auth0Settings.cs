using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Settings
{
    public class Auth0Settings
    {
        public string Domain { get; set; } = string.Empty; // e.g. your-tenant.eu.auth0.com
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty; // e.g. https://your-tenant.eu.auth0.com/api/v2/
    }
}
