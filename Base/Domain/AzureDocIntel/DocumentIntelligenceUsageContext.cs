using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.AzureDocIntel
{
    public sealed class DocumentIntelligenceUsageContext
    {
        public string Sku { get; init; } = "S0";          // Free | S0
        public string OperationType { get; init; } = ""; // Read | Prebuilt
        public int PagesInRequest { get; init; }
        public int PagesUsedThisMonth { get; init; }     // BEFORE this request
    }
}
