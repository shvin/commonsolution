using Azure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Microsoft.Graph;
using System.Net;

namespace AzureADOtpCustomEmail;

public class DisableSignUp
{
    private readonly ILogger<DisableSignUp> _logger;

    public DisableSignUp(ILogger<DisableSignUp> logger)
    {
        _logger = logger;
    }

    [Function("DisableSignUp")]
    public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", Route = null)] HttpRequestData req)
    {
        _logger.LogInformation("Processing request to disable sign-up.");

        // 1. Get the Flow ID from the query string (e.g., ?flowId=GUID)
        var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
        string flowId = query["flowId"];

        if (string.IsNullOrEmpty(flowId))
        {
            var badRequest = req.CreateResponse(HttpStatusCode.BadRequest);
            await badRequest.WriteStringAsync("Please provide a 'flowId' query parameter.");
            return badRequest;
        }

        try
        {
            // 2. Initialize Graph Client with Client Credentials
            var scopes = new[] { "https://graph.microsoft.com/.default" };
            var tenantId = "e88fe463-a2ef-4d5b-89cd-bbff21700c9f"; // Environment.GetEnvironmentVariable("AzureAd:TenantId");
            var clientId = "dfc4c970-fbb1-4947-a0f4-87bc1256f326"; // Environment.GetEnvironmentVariable("AzureAd:ClientId");
            var clientSecret = "e.Q8Q~G3SOgW~ny~XGVCjfA0.5RLwDSsgFKQPaJ1"; // Environment.GetEnvironmentVariable("AzureAd:ClientSecret");

            var clientSecretCredential = new ClientSecretCredential(tenantId, clientId, clientSecret);
            var graphClient = new GraphServiceClient(clientSecretCredential, scopes);

            // 3. Create the Request Body object
            // We use the specific OData types required by the API
            var updateEventFlow = new ExternalUsersSelfServiceSignUpEventsFlow
            {
                OdataType = "#microsoft.graph.externalUsersSelfServiceSignUpEventsFlow",
                OnInteractiveAuthFlowStart = new OnInteractiveAuthFlowStartExternalUsersSelfServiceSignUp
                {
                    OdataType = "#microsoft.graph.onInteractiveAuthFlowStartExternalUsersSelfServiceSignUp",
                    IsSignUpAllowed = false // <--- THIS DISABLES THE LINK
                }
            };

            // 4. Execute the PATCH request
            // Endpoint: PATCH /identity/authenticationEventsFlows/{id}
            await graphClient.Identity.AuthenticationEventsFlows[flowId]
                .PatchAsync(updateEventFlow);

            _logger.LogInformation($"Successfully disabled sign-up for Flow ID: {flowId}");

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Success! Sign-up disabled for flow {flowId}");
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating Graph API");
            var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
            await errorResponse.WriteStringAsync($"Error: {ex.Message}");
            return errorResponse;
        }
    }
}