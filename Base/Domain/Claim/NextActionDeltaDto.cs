using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class NextActionDeltaDto
    {
        [JsonPropertyName("changes")]  // handles lowercase
        public List<NextActionTaskDto> Changes { get; set; } = new();
    }
}
