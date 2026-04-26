using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentAI.Models
{
    public class BusinessUnit
    {
        public string Name { get; set; }           // e.g., "Insurance"
        public string Description { get; set; }    // e.g., "Documents related to claims, policies, repairs, etc."
        public float[] Embedding { get; set; }     // Vector to be precomputed and cached
    }
}
