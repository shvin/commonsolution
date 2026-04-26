using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using CS.Base.Domain.Http;
using CS.Base.Utilities;
using CS.Base.Utilities.JsonUtils;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.Http.Entities;
using CS.Infrastructure.Http.Interfaces;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace CS.Infrastructure.Http.Services
{
    public class CSHttpClient: ICSHttpClient
    {
        private /*static*/ readonly HttpClient _httpClient;
        /* Removed static and added readonly because otherwise
         * Lose DI lifetime control
         * Cause thread-safety and testability issues 
         * Similarly, added a new constructor (for backward compatibility)
         */
        private static string logSource = string.Empty;

        private readonly IEntityService<HttpLogEntity> _httpLogService;
        private readonly ILogger<CSHttpClient> _logger;

        // ✅ Existing constructor stays for legacy usage
        // new CSHttpClient() for Instantiating
        // ⚠️ Legacy constructor - triggers warning in IDE/build
        [Obsolete("This constructor is obsolete. Use dependency injection instead.")]
        /* This ensures that when someone writes this: var client = new CSHttpClient();
         * They will see a build warning like:
         * CS0618: 'CSHttpClient.CSHttpClient()' is obsolete: 'This constructor is obsolete. Use dependency injection instead.'
         */
        public CSHttpClient()
        {
            _httpClient = new HttpClient(); // used by older projects
        }

        // ✅ New constructor for DI
        // DI constructor AddHttpClient called for Instantiating
        // Usage : builder.Services.AddHttpClient<ICSHttpClient, CSHttpClient>();
        public CSHttpClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        public CSHttpClient(HttpClient httpClient, IEntityService<HttpLogEntity> httpLogService, ILogger<CSHttpClient> logger)
        {
            _httpClient = httpClient;
            _httpLogService = httpLogService;
            _logger = logger;
        }
        public async Task<CSHttpResponse> PostJsonAsync(CSHttpRequest csHttpRequest)
        {
            CSHttpResponse csHttpResponse = new CSHttpResponse();

            try
            {
                if (string.IsNullOrEmpty(csHttpRequest.Url))
                    throw new Exception(message: "No URL provided!");

                if (string.IsNullOrEmpty(csHttpRequest.Payload))
                    throw new Exception(message: "No Payload provided!");

                SystemTextJsonUseCase systemTextJsonUseCase = new SystemTextJsonUseCase();
                if (!systemTextJsonUseCase.IsValid(csHttpRequest.Payload))
                    throw new Exception(message: "Invalid JSON!");

                if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                {
                    if (string.IsNullOrEmpty(csHttpRequest.Token))
                    {
                        throw new Exception(message: "No Bearer Token provided!");
                    }
                    else
                    {
                        _httpClient.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                    }
                }

                var httpContent =
                        new StringContent(
                            //JsonConvert.SerializeObject(csHttpRequest.Payload),
                            csHttpRequest.Payload,
                            Encoding.UTF8,
                            "application/json");

                using var requestMessage = new HttpRequestMessage(HttpMethod.Post, csHttpRequest.Url)
                {
                    Content = httpContent
                };

                if (csHttpRequest.Headers is not null)
                {
                    foreach (var header in csHttpRequest.Headers)
                    {
                        requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                /*HttpResponseMessage httpResponse =
                    await _httpClient.PostAsync(csHttpRequest.Url, httpContent);*/
                HttpResponseMessage httpResponse = await _httpClient.SendAsync(requestMessage);

                string response = await httpResponse.Content.ReadAsStringAsync();
                //Console.WriteLine($"response => {response}");

                csHttpResponse.StatusCode = (int)httpResponse.StatusCode;

                if (httpResponse.IsSuccessStatusCode)
                {
                    csHttpResponse.IsSuccessfull = true;
                    csHttpResponse.ResponseHeaders = httpResponse.Headers.ToString();
                    csHttpResponse.Body = response;
                }
                else
                {
                    csHttpResponse.IsSuccessfull = false;
                    csHttpResponse.Body = response;                  // 🔥 PRESERVE JSON
                    csHttpResponse.StatusCode = (int)httpResponse.StatusCode;
                    csHttpResponse.ResponseHeaders = httpResponse.Headers.ToString();
                }
            }
            catch (Exception ex)
            {
                csHttpResponse.IsSuccessfull = false;
                csHttpResponse.ErrorDescription =
                    string.Concat($"{ex.Message}");
            }
            return csHttpResponse;
        }
        public async Task<CSHttpResponse> PostJsonWithLoggingAsync(CSHttpRequest csHttpRequest)
        {
            CSHttpResponse csHttpResponse = new CSHttpResponse();
            var stopwatch = new Stopwatch();

            // Validation
            if (string.IsNullOrEmpty(csHttpRequest.Url))
                throw new Exception(message: "No URL provided!");

            if (string.IsNullOrEmpty(csHttpRequest.Payload))
                throw new Exception(message: "No Payload provided!");

            SystemTextJsonUseCase systemTextJsonUseCase = new SystemTextJsonUseCase();
            if (!systemTextJsonUseCase.IsValid(csHttpRequest.Payload))
                throw new Exception(message: "Invalid JSON!");

            // 🧠 Local helper for deciding whether to retry
            bool ShouldRetry(CSHttpResponse r)
            {
                if (r == null) return true;
                if (r.IsSuccessfull) return false;

                int code = (int)r.StatusCode;
                // Retry on transient or throttling errors
                return code == 408 || code == 429 || (code >= 500 && code <= 599);
            }

            // 🚀 Execute HTTP call with retry/backoff
            csHttpResponse = await RetryPolicy.ExecuteWithRetryAsync(
                async () =>
                {
                    stopwatch.Restart();
                    var response = new CSHttpResponse();

                    try
                    {
                        if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                        {
                            if (string.IsNullOrWhiteSpace(csHttpRequest.Token))
                                throw new Exception("No Bearer Token provided!");

                            _httpClient.DefaultRequestHeaders.Authorization =
                                new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                        }

                        var httpContent = new StringContent(csHttpRequest.Payload, Encoding.UTF8, "application/json");
                        using var request = new HttpRequestMessage(HttpMethod.Post, csHttpRequest.Url)
                        {
                            Content = httpContent
                        };

                        if (csHttpRequest.Headers != null)
                        {
                            foreach (var header in csHttpRequest.Headers)
                                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                        }

                        var httpResponse = await _httpClient.SendAsync(request);

                        response.StatusCode = (int)httpResponse.StatusCode;
                        response.ResponseHeaders = httpResponse.Headers.ToString();
                        response.Body = await httpResponse.Content.ReadAsStringAsync();
                        response.IsSuccessfull = httpResponse.IsSuccessStatusCode;

                        if (!response.IsSuccessfull)
                        {
                            response.ErrorDescription = $"HTTP {(int)httpResponse.StatusCode}: {response.Body}";
                        }
                    }
                    catch (Exception ex)
                    {
                        int errorLine = Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')));
                        response.IsSuccessfull = false;
                        response.ErrorDescription = string.Concat($"Error @ line# {errorLine} : {ex.Message}");
                    }
                    finally
                    {
                        stopwatch.Stop();
                        await LogToTableAsync(csHttpRequest, response, stopwatch.ElapsedMilliseconds);
                    }

                    return response;
                },
                shouldRetry: ShouldRetry,
                maxRetries: 3,
                initialDelayMs: 500
            );

            return csHttpResponse;
        }
        public async Task<CSHttpResponse> PatchJsonAsync(CSHttpRequest csHttpRequest)
        {
            var csHttpResponse = new CSHttpResponse();
            var stopwatch = new Stopwatch();

            // 🧩 Basic validation
            if (string.IsNullOrWhiteSpace(csHttpRequest.Url))
                throw new ArgumentException("No URL provided!");
            if (string.IsNullOrWhiteSpace(csHttpRequest.Payload))
                throw new ArgumentException("No Payload provided!");

            // 🧠 Predicate for transient retry conditions
            bool ShouldRetry(CSHttpResponse r)
            {
                if (r == null) return true;
                if (r.IsSuccessfull) return false;

                int code = (int)r.StatusCode;
                // Retry on transient errors (timeout, throttling, or 5xx)
                return code == 408 || code == 429 || (code >= 500 && code <= 599);
            }

            // 🚀 Execute with retry + exponential backoff
            csHttpResponse = await RetryPolicy.ExecuteWithRetryAsync(
                async () =>
                {
                    stopwatch.Restart();
                    var response = new CSHttpResponse();

                    try
                    {
                        // Set Authorization header
                        if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                        {
                            if (string.IsNullOrWhiteSpace(csHttpRequest.Token))
                                throw new Exception("No Bearer Token provided!");

                            _httpClient.DefaultRequestHeaders.Authorization =
                                new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                        }

                        // Prepare PATCH request
                        var content = new StringContent(csHttpRequest.Payload, Encoding.UTF8, "application/json");

                        using var request = new HttpRequestMessage(new HttpMethod("PATCH"), csHttpRequest.Url)
                        {
                            Content = content
                        };

                        // Add headers if provided
                        if (csHttpRequest.Headers != null)
                        {
                            foreach (var header in csHttpRequest.Headers)
                                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                        }

                        // Perform HTTP call
                        var httpResponse = await _httpClient.SendAsync(request);

                        response.StatusCode = (int)httpResponse.StatusCode;
                        response.ResponseHeaders = httpResponse.Headers.ToString();
                        response.Body = await httpResponse.Content.ReadAsStringAsync();
                        response.IsSuccessfull = httpResponse.IsSuccessStatusCode;

                        if (!response.IsSuccessfull)
                            response.ErrorDescription = $"HTTP {(int)httpResponse.StatusCode}: {response.Body}";
                    }
                    catch (Exception ex)
                    {
                        response.IsSuccessfull = false;
                        response.ErrorDescription = ex.Message;
                    }
                    finally
                    {
                        stopwatch.Stop();
                        await LogToTableAsync(csHttpRequest, response, stopwatch.ElapsedMilliseconds);
                    }

                    return response;
                },
                shouldRetry: ShouldRetry,
                maxRetries: 3,
                initialDelayMs: 500
            );

            return csHttpResponse;
        }
        public async Task<CSHttpResponse> GetQueryParametersAsync(CSHttpRequest csHttpRequest)
        {
            CSHttpResponse csHttpResponse = new CSHttpResponse();

            try
            {
                if (string.IsNullOrEmpty(csHttpRequest.Url))
                    throw new Exception(message: "No URL provided!");

                if (csHttpRequest.QueryParameters.Count == 0)
                    throw new Exception(message: "No query parameters provided!");

                if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                {
                    if (string.IsNullOrEmpty(csHttpRequest.Token))
                        throw new Exception(message: "No Bearer Token provided!");
                }
                else
                {
                    _httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                }

                /* Ref for below code:
                 * https://dotnetteach.com/blog/working-with-query-parameters-in-csharp-httpclient
                 */
                string queryString = string.Join("&", csHttpRequest.QueryParameters.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));

                HttpResponseMessage httpResponse =
                    await _httpClient.GetAsync($"{csHttpRequest.Url}?{queryString}");

                string response = await httpResponse.Content.ReadAsStringAsync();

                if (httpResponse.IsSuccessStatusCode)
                {
                    csHttpResponse.ResponseHeaders = httpResponse.Headers.ToString();
                    response = await httpResponse.Content.ReadAsStringAsync();
                    csHttpResponse.Body = response;
                }
                else
                {
                    throw new Exception($"HttpError: {httpResponse.StatusCode}: {response}");
                }
            }
            catch (Exception ex)
            {
                int errorLine = Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')));

                csHttpResponse.IsSuccessfull = false;
                //csHttpResponse.ErrorSource = logSource;
                csHttpResponse.ErrorDescription =
                    string.Concat($"Error @ line# {errorLine} : {ex.Message}");
            }
            return csHttpResponse;
        }
        public async Task<CSHttpResponse> GetAsync(CSHttpRequest csHttpRequest)
        {
            CSHttpResponse csHttpResponse = new CSHttpResponse();

            try
            {
                if (string.IsNullOrEmpty(csHttpRequest.Url))
                    throw new Exception(message: "No URL provided!");

                // Authorization
                if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                {
                    if (string.IsNullOrEmpty(csHttpRequest.Token))
                        throw new Exception(message: "No Bearer Token provided!");

                    _httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                }

                // Use explicit HttpRequestMessage so we can add headers
                using var requestMessage = new HttpRequestMessage(HttpMethod.Get, csHttpRequest.Url);

                // Add custom headers
                if (csHttpRequest.Headers is not null)
                {
                    foreach (var header in csHttpRequest.Headers)
                    {
                        requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                var httpResponse = await _httpClient.SendAsync(requestMessage);
                string response = await httpResponse.Content.ReadAsStringAsync();

                if (httpResponse.IsSuccessStatusCode)
                {
                    csHttpResponse.ResponseHeaders = httpResponse.Headers.ToString();
                    csHttpResponse.Body = response;
                }
                else
                {
                    throw new Exception($"HttpError: {httpResponse.StatusCode}: {response}");
                }
            }
            catch (Exception ex)
            {
                int errorLine = Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')));

                csHttpResponse.IsSuccessfull = false;
                csHttpResponse.ErrorDescription =
                    string.Concat($"Error @ line# {errorLine} : {ex.Message}");
            }

            return csHttpResponse;
        }
        public async Task<CSHttpResponse> PutAsync(CSHttpRequest csHttpRequest)
        {
            CSHttpResponse csHttpResponse = new CSHttpResponse();

            try
            {
                if (string.IsNullOrEmpty(csHttpRequest.Url))
                    throw new Exception(message: "No URL provided!");

                if (string.IsNullOrEmpty(csHttpRequest.Payload))
                    throw new Exception(message: "No Payload provided!");

                if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                {
                    if (string.IsNullOrEmpty(csHttpRequest.Token))
                        throw new Exception(message: "No Bearer Token provided!");
                }
                else
                {
                    _httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                }

                var httpContent =
                        new StringContent(
                            csHttpRequest.Payload,
                            Encoding.UTF8,
                            "application/json");

                using var requestMessage = new HttpRequestMessage(HttpMethod.Put, csHttpRequest.Url)
                {
                    Content = httpContent
                };

                if (csHttpRequest.Headers is not null)
                {
                    foreach (var header in csHttpRequest.Headers)
                    {
                        requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                /*HttpResponseMessage httpResponse =
                    await _httpClient.PutAsync(csHttpRequest.Url, httpContent);*/
                HttpResponseMessage httpResponse = await _httpClient.SendAsync(requestMessage);

                string response = await httpResponse.Content.ReadAsStringAsync();

                if (httpResponse.IsSuccessStatusCode)
                {
                    csHttpResponse.ResponseHeaders = httpResponse.Headers.ToString();
                    response = await httpResponse.Content.ReadAsStringAsync();
                    csHttpResponse.Body = response;
                }
                else
                {
                    throw new Exception($"HttpError: {httpResponse.StatusCode}: {response}");
                }
            }
            catch (Exception ex)
            {
                int errorLine = Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')));

                csHttpResponse.IsSuccessfull = false;
                //csHttpResponse.ErrorSource = logSource;
                csHttpResponse.ErrorDescription =
                    string.Concat($"Error @ line# {errorLine} : {ex.Message}");
            }
            return csHttpResponse;
        }
        public async Task<CSHttpResponse> DeleteAsync(CSHttpRequest csHttpRequest)
        {
            CSHttpResponse csHttpResponse = new CSHttpResponse();

            try
            {
                if (string.IsNullOrEmpty(csHttpRequest.Url))
                    throw new Exception(message: "No URL provided!");

                if (csHttpRequest.AuthZType == CSHttpRequestAuthZType.BearerToken)
                {
                    if (string.IsNullOrEmpty(csHttpRequest.Token))
                        throw new Exception(message: "No Bearer Token provided!");
                }
                else
                {
                    _httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", csHttpRequest.Token);
                }

                HttpResponseMessage httpResponse = await _httpClient.DeleteAsync(csHttpRequest.Url);

                string response = await httpResponse.Content.ReadAsStringAsync();

                if (httpResponse.IsSuccessStatusCode)
                {
                    csHttpResponse.ResponseHeaders = httpResponse.Headers.ToString();
                    response = await httpResponse.Content.ReadAsStringAsync();
                    csHttpResponse.Body = response;
                }
                else
                {
                    throw new Exception($"HttpError: {httpResponse.StatusCode}: {response}");
                }
            }
            catch (Exception ex)
            {
                int errorLine = Convert.ToInt32(ex.StackTrace.Substring(ex.StackTrace.LastIndexOf(' ')));

                csHttpResponse.IsSuccessfull = false;
                //csHttpResponse.ErrorSource = logSource;
                csHttpResponse.ErrorDescription =
                    string.Concat($"Error @ line# {errorLine} : {ex.Message}");
            }
            return csHttpResponse;
        }
        private async Task LogToTableAsync(CSHttpRequest request, CSHttpResponse response, long durationMs)
        {
            try
            {
                var entity = new HttpLogEntity
                {
                    PartitionKey = DateTime.UtcNow.ToString("yyyyMMdd"),
                    RowKey = Guid.NewGuid().ToString(),
                    Method = request.MethodType,
                    Url = request.Url,
                    StatusCode = (int)response.StatusCode,
                    RequestPayload = request.Payload?.Length > 1000 ? request.Payload[..1000] + "..." : request.Payload,
                    ResponseBody = response.Body?.Length > 1000 ? response.Body[..1000] + "..." : response.Body,
                    ErrorMessage = response.ErrorDescription,
                    DurationMs = durationMs.ToString(),
                    CreatedOn = DateTime.UtcNow,
                    CreatedBy = "system"
                };

                await _httpLogService.UpsertAsync(entity);
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to write HTTP log: {ex.Message}");
            }
        }
    }
}
