using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;

namespace AzureADOtpCustomEmail;

public class GetUserFlowsFunction
{
    private readonly ILogger<GetUserFlowsFunction> _logger;
    private readonly GraphServiceClient _graphClient;

    public GetUserFlowsFunction(ILogger<GetUserFlowsFunction> logger, GraphServiceClient graphClient)
    {
        _logger = logger;
        _graphClient = graphClient;
    }

    [Function("ListUserFlows")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequest req)
    {
        _logger.LogInformation("C# HTTP trigger function processing a request to list User Flows.");

        try
        {
            // API Call: GET /identity/authenticationEventsFlows
            var result = await _graphClient.Identity.AuthenticationEventsFlows.GetAsync();

            // Simplify response for the client
            var flowList = new List<object>();

            if (result?.Value != null)
            {
                foreach (var flow in result.Value)
                {
                    flowList.Add(new
                    {
                        Id = flow.Id,
                        DisplayName = flow.DisplayName,
                        Description = flow.Description,
                        // OData type tells you if it's a SignUp flow, etc.
                        Type = flow.OdataType
                    });
                }
            }

            return new OkObjectResult(flowList);
        }
        catch (ServiceException ex)
        {
            _logger.LogError($"Graph API Error: {ex.Message}");
            return new ObjectResult(new { error = ex.Message }) { StatusCode = 500 };
        }
        catch (Exception ex)
        {
            _logger.LogError($"General Error: {ex.Message}");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}

/*[
  {
    "id": "b06d3587-8566-44a6-97d1-0b9e696990f6",
    "displayName": "febc548a-46c4-47d7-9301-85e0f9ba0350_Quickstart User Flow 56z76d",
    "description": null,
    "type": "#microsoft.graph.externalUsersSelfServiceSignUpEventsFlow"
  },
  {
    "id": "195eaca9-41fa-4ed5-a98c-f6793a089ab6",
    "displayName": "SU",
    "description": null,
    "type": "#microsoft.graph.externalUsersSelfServiceSignUpEventsFlow"
  },
  {
    "id": "05fe45d5-9fbc-4bb0-8fcf-bfa3f4b74bce",
    "displayName": "SignUpSignIn",
    "description": null,
    "type": "#microsoft.graph.externalUsersSelfServiceSignUpEventsFlow"
  },
  {
    "id": "ee9b8eea-248d-417d-a46f-fecfa2dab715",
    "displayName": "NewSUSI",
    "description": null,
    "type": "#microsoft.graph.externalUsersSelfServiceSignUpEventsFlow"
  }
]*/