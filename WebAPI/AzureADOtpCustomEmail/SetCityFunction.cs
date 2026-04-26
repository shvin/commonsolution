using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AzureADOtpCustomEmail;

public class SetCityFunction
{
    private readonly ILogger<SetCityFunction> _logger;

    public SetCityFunction(ILogger<SetCityFunction> logger)
    {
        _logger = logger;
    }

    [Function("SetCityNEW")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("C# HTTP trigger function processed a request.");
        _logger.LogInformation("=== SetCity Function Started ===");

        // 1. Log Incoming Request
        string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        _logger.LogInformation($"Incoming Request: {requestBody}");

        // 2. BUILD RESPONSE (SAFE MODE)
        // We use "continueWithDefaultBehavior" just to pass validation.
        var responseObj = new ResponseRoot
        {
            Data = new ResponseData
            {
                // CRITICAL FIX: Must be @odata.type
                ODataType = "microsoft.graph.onAttributeCollectionStartResponseData",

                Actions = new List<ResponseAction>
                {
                    new ResponseAction
                    {
                        // Action: Set Values
                        ODataType = "microsoft.graph.attributeCollectionStart.setPrefillValues",
                        Inputs = new Dictionary<string, object>
                        {
                            { "city", "Putten" }
                        }
                    }
                }
            }
        };

        // 3. SERIALIZE & RETURN
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json; charset=utf-8");

        var jsonString = JsonSerializer.Serialize(responseObj);

        _logger.LogInformation($"Outgoing Response: {jsonString}");

        await response.WriteStringAsync(jsonString);
        return response;
    }
    // === CLASSES WITH CORRECT @odata.type ===
    public class ResponseRoot
    {
        [JsonPropertyName("data")]
        public ResponseData Data { get; set; }
    }

    public class ResponseData
    {
        // CRITICAL: Azure requires @odata.type
        [JsonPropertyName("@odata.type")]
        public string ODataType { get; set; }

        [JsonPropertyName("actions")]
        public List<ResponseAction> Actions { get; set; }
    }

    public class ResponseAction
    {
        // CRITICAL: Azure requires @odata.type
        [JsonPropertyName("@odata.type")]
        public string ODataType { get; set; }

        // Inputs are NOT needed for 'continueWithDefaultBehavior'
        // We make it nullable to ignore it during serialization when null
        [JsonPropertyName("inputs")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, object> Inputs { get; set; }
    }
}