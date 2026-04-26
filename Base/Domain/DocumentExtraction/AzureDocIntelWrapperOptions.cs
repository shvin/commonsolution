using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class AzureDocIntelWrapperOptions
    {
        public Uri Endpoint { get; init; } = default!;
        public string ApiKey { get; init; } = default!; // or use TokenCredential in production
        public int MaxRetries { get; init; } = 3;
        public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(1);
    }
}
