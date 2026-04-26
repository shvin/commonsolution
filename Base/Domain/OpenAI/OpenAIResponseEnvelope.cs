using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIResponseEnvelope
    {
        [JsonPropertyName("usage")]
        public OpenAIUsageDto? Usage { get; set; }
    }
}
