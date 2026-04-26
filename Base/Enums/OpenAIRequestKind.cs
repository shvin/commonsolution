using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum OpenAIRequestKind
    {
        ChatCompletion,
        FunctionCall,
        Embedding
    }
    public static class OpenAIRequestKindMetadata
    {
        private static readonly IReadOnlyDictionary<OpenAIRequestKind, string> EndpointMap =
            new Dictionary<OpenAIRequestKind, string>
            {
                [OpenAIRequestKind.ChatCompletion] = "chat/completions",
                [OpenAIRequestKind.FunctionCall] = "chat/completions",
                [OpenAIRequestKind.Embedding] = "embeddings"
            };

        public static string GetEndpoint(this OpenAIRequestKind kind)
        {
            if (!EndpointMap.TryGetValue(kind, out var endpoint))
                throw new NotSupportedException($"No endpoint defined for {kind}");

            return endpoint;
        }
    }
}
