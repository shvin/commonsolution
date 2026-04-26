using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using CS.Infrastructure.Http.Interfaces;
using CS.Base.Domain.Http;
using CS.Base.Enums;

namespace CS.Infra.AzureDocIntel
{
    /// <summary>
    /// REST client wrapper for Azure Document Intelligence 
    /// using ICSHttpClient + 2024-11-30 API version.
    /// Supports Markdown output and rich content structure.
    /// </summary>
    public class DocIntelRestClient
    {
        private readonly ICSHttpClient _http;
        private readonly string _endpoint;
        private readonly string _apiKey;
        private string _blobSasUrl;

        public DocIntelRestClient(
            ICSHttpClient http,
            string endpoint,
            string apiKey = null)
        {
            _http = http;
            _endpoint = endpoint.TrimEnd('/');
            _apiKey = apiKey;
        }

        // =============================================================
        //  PUBLIC API
        // =============================================================

        /// <summary>
        /// Calls REST API and returns the FULL JSON response 
        /// (content.markdown + content.pages + spans + metadata).
        /// </summary>
        public async Task<string> AnalyzeAsMarkdownAsync(string modelId, string blobSasUrl)
        {
            _blobSasUrl = blobSasUrl;
            string analyzeUrl = BuildAnalyzeUrl(modelId);

            var payload = new
            {
                urlSource = blobSasUrl
            };

            var req = new CSHttpRequest
            {
                Url = analyzeUrl,
                MethodType = HttpMethodType.POST,
                Payload = JsonConvert.SerializeObject(payload),
                Headers = BuildHeaders(),
                AuthZType = CSHttpRequestAuthZType.None,
                Token = null
            };

            //Console.WriteLine($"Calling DocIntel to extract {_blobSasUrl}");
            // STEP 1 — Analyze request
            var response = await _http.PostJsonAsync(req);

            if (!response.IsSuccessfull)
                throw new Exception($"Filed to analyze {_blobSasUrl}: {response.ErrorDescription}");

            // STEP 2 — Get operation-location
            string operationUrl = ExtractOperationLocation(response.ResponseHeaders);
            if (string.IsNullOrWhiteSpace(operationUrl))
                throw new Exception($"Failed to analyze {_blobSasUrl}: operation-location header missing!");

            // STEP 3 — Polling
            return await PollForCompletionAsync(operationUrl);
        }

        /// <summary>
        /// Returns ONLY the Markdown portion of analysis.
        /// </summary>
        public async Task<string> AnalyzeAndGetMarkdownAsync(string modelId, string blobSasUrl)
        {
            string json = await AnalyzeAsMarkdownAsync(modelId, blobSasUrl);

            dynamic parsed = JsonConvert.DeserializeObject(json);
            return parsed?.content?.markdown ?? string.Empty;
        }

        // =============================================================
        //  INTERNAL HELPERS
        // =============================================================

        private string BuildAnalyzeUrl(string modelId)
        {
            return $"{_endpoint}/documentintelligence/documentModels/{modelId}:analyze" +
                   "?_overload=analyzeDocument" +
                   "&api-version=2024-11-30" +
                   "&outputContentFormat=markdown" +
                   "&stringIndexType=utf16CodeUnit";
        }

        private Dictionary<string, string> BuildHeaders()
        {
            var headers = new Dictionary<string, string>
            {
                { "Content-Type", "application/json" }
            };

            if (!string.IsNullOrWhiteSpace(_apiKey))
                headers["Ocp-Apim-Subscription-Key"] = _apiKey;

            return headers;
        }

        // Extract "operation-location" header from initial POST response
        private static string ExtractOperationLocation(string responseHeaders)
        {
            if (string.IsNullOrWhiteSpace(responseHeaders))
                return null;

            var line = responseHeaders
                .Split('\n')
                .FirstOrDefault(x =>
                    x.Trim().StartsWith("operation-location", StringComparison.OrdinalIgnoreCase));

            if (line == null)
                return null;

            return line.Split(':', 2)[1].Trim();
        }

        /// <summary>
        /// Polls the operation-location URL until DI completes.
        /// </summary>
        private async Task<string> PollForCompletionAsync(string operationUrl)
        {
            while (true)
            {
                //Console.WriteLine($"Polling DocIntel for {_blobSasUrl}");
                var req = new CSHttpRequest
                {
                    Url = operationUrl,
                    MethodType = HttpMethodType.GET,
                    Headers = BuildHeaders(),
                    AuthZType = CSHttpRequestAuthZType.None, // prevent overriding Ocp-Apim-Subscription-Key
                    Token = null
                };

                var resp = await _http.GetAsync(req);

                if (!resp.IsSuccessfull)
                    throw new Exception($"Polling failed for: {_blobSasUrl}. Error : {resp.ErrorDescription}");

                dynamic obj = JsonConvert.DeserializeObject(resp.Body);
                string status = obj?.status;
                //Console.WriteLine($"status : {status}\n");
                if (status == "completed" || status == "succeeded" || status == "failed")
                {
                    //Console.WriteLine($"DocIntel successfully extracted from : {_blobSasUrl}");
                    return resp.Body;
                }

                await Task.Delay(1500);
            }
        }
    }
}
