using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentIndexing
{
    public class IndexResult
    {
        public bool Success { get; set; }
        public string? Provider { get; set; }
        public string? ExternalId { get; set; } // Pinecone id / Azure search key
        public string? ErrorMessage { get; set; }
    }
}
