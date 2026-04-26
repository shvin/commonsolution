using CS.Base.Domain.Http;
using CS.Base.Domain.OpenAI;
using CS.Base.Enums;
using CS.Base.Settings;
using CS.Infra.OpenAI.Exceptions;
using CS.Infrastructure.Http.Interfaces;
using CS.Infrastructure.Http.Services;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CS.Infrastructure.LLM;
using System.Text.Json.Serialization;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using System.Reflection;
using Newtonsoft.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace CS.Infra.OpenAI.Clients
{
    public abstract class OpenAIClientBase
    {
        protected readonly ICSHttpClient _csHttpClient;
        protected readonly string _authToken;
        protected readonly IOptions<OpenAISettings> _options;
        protected readonly IAIExecutionContextAccessor _aiContext;
        protected readonly IOpenAIUsageTracker _OAIUsageTracker;
        protected OpenAIClientBase(
            ICSHttpClient csHttpClient
            , IOptions<OpenAISettings> options
            , IAIExecutionContextAccessor aiContext
            , IOpenAIUsageTracker OAIUsageTracker)
        {
            _csHttpClient = csHttpClient;
            _authToken = options.Value.ApiKey;
            _options = options;
            _aiContext = aiContext;
            _OAIUsageTracker = OAIUsageTracker;
        }

        protected async Task<string> PostOpenAIAsync(string endpoint, object payload)
        {
            var contextDump = 
                _aiContext.Current == null ? 
                "<AIExecutionContext is NULL>" 
                : JsonSerializer.Serialize(_aiContext.Current,new JsonSerializerOptions{
                    WriteIndented = true,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull});

            // For debugging
            Console.WriteLine(contextDump);
            
            var request = new CSHttpRequest
            {
                Url = $"{_options.Value.BaseUrl}{endpoint}",
                AuthZType = CSHttpRequestAuthZType.BearerToken,
                Token = _authToken,
                Payload = JsonSerializer.Serialize(payload)
            };

            CSHttpResponse response;

            try
            {
                response = await _csHttpClient.PostJsonAsync(request);
                
                await _OAIUsageTracker.TrackAsync(new OpenAIUsageContext
                {
                    Model = "gpt-4o",
                    Endpoint = endpoint,
                    RequestBody = JsonConvert.SerializeObject(payload),
                    ResponseBody = response.Body,

                    TenantId = _aiContext.Current?.TenantId,
                    EntityPublicId = _aiContext.Current?.EntityPublicId,
                    ExecutionId = _aiContext.Current?.ExecutionId,
                    CommandName = _aiContext.Current?.CommandName,
                    CorrelationId = _aiContext.Current?.CorrelationId
                });
            }
            catch (Exception ex)
            {
                // 🔥 Wrap unexpected exceptions (e.g., serialization, network issues)
                throw new OpenAIClientException("Request to OpenAI failed", ex);
            }

            if (!response.IsSuccessfull)
            {
                ThrowOpenAIException(response);
            }

            return response.Body!;
        }
        protected async Task<string> PostOpenAIAsync(OpenAIRequest request)
        {
            string endpoint;
            object payload;

            switch (request.Kind)
            {
                case OpenAIRequestKind.Embedding:
                    endpoint = "embeddings";
                    payload = new
                    {
                        model = request.Model,
                        input = request.Input
                    };
                    break;

                case OpenAIRequestKind.FunctionCall:
                    endpoint = "chat/completions";
                    payload = new
                    {
                        model = request.Model,
                        temperature = request.Temperature ?? 0,
                        messages = request.Messages,
                        functions = request.Functions,
                        function_call = request.FunctionCall
                    };
                    break;

                case OpenAIRequestKind.ChatCompletion:
                    endpoint = "chat/completions";
                    payload = new
                    {
                        model = request.Model,
                        temperature = request.Temperature ?? 0,
                        messages = request.Messages
                    };
                    break;

                default:
                    throw new NotSupportedException(
                        $"Unsupported OpenAI request kind: {request.Kind}");
            }

            // 🔁 Delegate to existing method
            return await PostOpenAIAsync(endpoint, payload);
        }
        private static void ThrowOpenAIException(CSHttpResponse response)
        {
            OpenAIErrorResponse? error = null;

            try
            {
                error = JsonSerializer.Deserialize<OpenAIErrorResponse>(response.Body);
            }
            catch
            {
                // swallow parse errors safely
            }

            var message = error?.Error?.Message
                ?? response.ErrorDescription
                ?? "OpenAI request failed";

            var code = error?.Error?.Code;

            var kind = response.StatusCode switch
            {
                400 when code == "context_length_exceeded"
                    => OpenAIErrorKind.TokenLimitExceeded,

                429
                    => OpenAIErrorKind.RateLimitExceeded,

                400
                    => OpenAIErrorKind.InvalidRequest,

                401 or 403
                    => OpenAIErrorKind.Unauthorized,

                500 or 502 or 503
                    => OpenAIErrorKind.ServiceUnavailable,

                _ => OpenAIErrorKind.Unknown
            };

            throw new OpenAIClientException(
                message,
                kind,
                response.StatusCode,
                code
            );
        }
    }
}
