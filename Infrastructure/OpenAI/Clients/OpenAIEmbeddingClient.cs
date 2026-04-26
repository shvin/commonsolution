using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Interfaces;
using CS.Infrastructure.Http.Interfaces;
using CS.Infrastructure.Http.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAIEmbeddingClient : OpenAIClientBase, IOpenAIEmbeddingClient
    {
        public OpenAIEmbeddingClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }

        public async Task<float[]> GetEmbeddingAsync(string input)
        {
            var payload = new
            {
                input,
                model = "text-embedding-3-small"
            };

            string rawJson = await PostOpenAIAsync("embeddings", payload);
                /*new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"));*/

            using var doc = JsonDocument.Parse(rawJson);
            return doc.RootElement
                      .GetProperty("data")[0]
                      .GetProperty("embedding")
                      .EnumerateArray()
                      .Select(x => x.GetSingle())
                      .ToArray();
        }
    }
}
