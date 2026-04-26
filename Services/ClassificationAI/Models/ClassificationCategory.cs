using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClassificationAI.Models
{
    public class ClassificationCategory
    {
        public string Name { get; set; }            // e.g., "Receipt", "Contract"
        public string Description { get; set; }     // e.g., "Payment confirmation receipts"
        public float[] Embedding { get; set; }      // Pre-computed embedding vector
    }
}
