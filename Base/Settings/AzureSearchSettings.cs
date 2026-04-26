using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Settings
{
    public class AzureSearchSettings
    {
        public string ApiKey { get; set; } = default!;
        public string BaseUrl { get; set; } = default!; // e.g., https://<service>.search.windows.net
        public string ApiVersion { get; set; } = "2024-07-01";
    }
}
