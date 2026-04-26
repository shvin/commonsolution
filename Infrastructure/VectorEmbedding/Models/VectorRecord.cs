using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.VectorEmbedding.Models
{
    public class VectorRecord
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public float[] Values { get; set; } = Array.Empty<float>();
        public Dictionary<string, object> Metadata { get; set; } = new();
    }
}
