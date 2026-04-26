using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System.Net;

namespace AzureADOtpCustomEmail;

public class TokenIssuanceStartHandler
{
    private readonly ILogger<TokenIssuanceStartHandler> _logger;

    public TokenIssuanceStartHandler(ILogger<TokenIssuanceStartHandler> logger)
    {
        _logger = logger;
    }

    [Function("TokenIssuanceStart")]
    public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
    {
        _logger.LogInformation("===============================================================");
        _logger.LogInformation("TokenIssuanceStart Function Triggered");
        _logger.LogInformation("Timestamp: {Time}", DateTime.UtcNow);
        _logger.LogInformation("CorrelationId: {CorrelationId}", req.FunctionContext.InvocationId);

        // 1. Log Request Metadata
        LogRequestHeaders(req);

        // 2. Read and Log Raw Request Body
        string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        _logger.LogInformation("---------------------------------------------------------------");
        _logger.LogInformation("RAW REQUEST BODY:");
        _logger.LogInformation(requestBody);
        _logger.LogInformation("---------------------------------------------------------------");

        try
        {
            // 3. Deserialize Request
            // We use JObject first to safely inspect unknown fields without breaking
            var data = JsonConvert.DeserializeObject<JObject>(requestBody);

            // Validate Event Type
            string eventType = data?["type"]?.ToString();
            if (eventType != "microsoft.graph.authenticationEvent.tokenIssuanceStart")
            {
                _logger.LogWarning($"Invalid event type received: {eventType}. Expecting 'microsoft.graph.authenticationEvent.tokenIssuanceStart'.");
                return await CreateErrorResponse(req, HttpStatusCode.BadRequest, "Invalid event type");
            }

            // 4. Extract Key Information for Logic
            var authContext = data?["data"]?["authenticationContext"];
            var user = authContext?["user"];

            string userId = user?["id"]?.ToString();
            string userUpn = user?["userPrincipalName"]?.ToString();
            string correlationId = data?["data"]?["authenticationContext"]?["correlationId"]?.ToString();
            string tenantId = data?["source"]?.ToString();

            _logger.LogInformation($"Processing Logic for User: {userUpn} (ID: {userId})");
            _logger.LogInformation($"Tenant Source: {tenantId}");
            _logger.LogInformation($"Entra Correlation ID: {correlationId}");

            // -----------------------------------------------------------------------
            // 5. CUSTOM BUSINESS LOGIC HERE
            // -----------------------------------------------------------------------
            var claimsToAdd = new Dictionary<string, object>();

            /*// Example: Add a timestamp claim
            claimsToAdd.Add("Ext_ValidationTime", DateTime.UtcNow.ToString("o"));

            // Example: Add a correlation ID for tracking
            claimsToAdd.Add("Ext_CorrelationId", req.FunctionContext.InvocationId);*/

            /*// Example: Conditional Logic
            if (userUpn != null && userUpn.Contains("@contoso.com"))
            {
                _logger.LogInformation("User is internal employee. Assigning 'Employee' role.");
                claimsToAdd.Add("Ext_Role", "Employee");
                claimsToAdd.Add("Ext_AccessLevel", 5);
            }
            else
            {
                _logger.LogInformation("User is external/guest. Assigning 'Guest' role.");
                claimsToAdd.Add("Ext_Role", "Guest");
                claimsToAdd.Add("Ext_AccessLevel", 1);
            }*/

            // -----------------------------------------------------------------------

            // 6. Construct the Response Object
            // The schema must match 'microsoft.graph.onTokenIssuanceStartResponseData'
            var responseModel = new
            {
                data = new
                {
                    // REQUIRED: OData type for the response data
                    @odata_type = "microsoft.graph.onTokenIssuanceStartResponseData",

                    actions = new[]
                    {
                            new
                            {
                                // REQUIRED: OData type for the action
                                @odata_type = "microsoft.graph.tokenIssuanceStart.provideClaimsForToken",
                                claims = claimsToAdd
                            }
                        }
                }
            };

            // 7. Serialize and Log Response
            // Note: We use specific settings to ensure @odata.type properties are serialized correctly (underscores to dots)
            var jsonSettings = new JsonSerializerSettings
            {
                ContractResolver = new ODataContractResolver()
            };

            string responseJson = JsonConvert.SerializeObject(responseModel, Formatting.Indented, jsonSettings);

            _logger.LogInformation("---------------------------------------------------------------");
            _logger.LogInformation("GENERATED RESPONSE:");
            _logger.LogInformation(responseJson);
            _logger.LogInformation("---------------------------------------------------------------");

            // 8. Return Success
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "application/json; charset=utf-8");
            await response.WriteStringAsync(responseJson);

            _logger.LogInformation("Response sent successfully.");
            _logger.LogInformation("===============================================================");
            return response;

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CRITICAL ERROR processing TokenIssuanceStart request.");
            return await CreateErrorResponse(req, HttpStatusCode.InternalServerError, "Internal processing error");
        }
    }
    private void LogRequestHeaders(HttpRequestData req)
    {
        _logger.LogInformation("Request Headers:");
        foreach (var header in req.Headers)
        {
            // Redact sensitive headers
            if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation($"  {header.Key}: [REDACTED]");
            }
            else
            {
                _logger.LogInformation($"  {header.Key}: {string.Join(", ", header.Value)}");
            }
        }
    }

    private async Task<HttpResponseData> CreateErrorResponse(HttpRequestData req, HttpStatusCode statusCode, string message)
    {
        var response = req.CreateResponse(statusCode);
        await response.WriteStringAsync(JsonConvert.SerializeObject(new { error = message }));
        return response;
    }
}
// Helper to handle the special "@odata.type" serialization requirement
// C# properties cannot contain dots, but the JSON requires "odata.type".
// This resolver replaces "odata_type" in C# with "odata.type" in JSON.
public class ODataContractResolver : DefaultContractResolver
{
    protected override string ResolvePropertyName(string propertyName)
    {
        if (propertyName == "odata_type")
        {
            return "@odata.type";
        }
        return base.ResolvePropertyName(propertyName);
    }
}