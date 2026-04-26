using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenAI
{
    public sealed class OpenAIPayloadBlobRefs
    {
        public string RequestBlobUri { get; init; } = default!;
        public string ResponseBlobUri { get; init; } = default!;
    }
}
