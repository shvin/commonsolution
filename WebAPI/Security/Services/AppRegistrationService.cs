using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using System.Text;
using System.Text.Json;
using WebApplication = Microsoft.Graph.Models.WebApplication;

namespace CS.WebAPI.Security.Services
{
    public class AppRegistrationService
    {
        private readonly HttpClient _httpClient;
        private readonly string _tenantId;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly string _authority;

        public AppRegistrationService(IConfiguration configuration)
        {
            _tenantId = configuration["AzureAd:TenantId"];
            _clientId = configuration["AzureAd:ClientId"];
            _clientSecret = configuration["AzureAd:ClientSecret"];
            _authority = $"https://login.microsoftonline.com/{_tenantId}";

            _httpClient = new HttpClient();
        }

        private async Task<string> GetAccessTokenAsync()
        {
            var requestBody = new FormUrlEncodedContent(new[]
            {
            new KeyValuePair<string, string>("grant_type", "client_credentials"),
            new KeyValuePair<string, string>("client_id", _clientId),
            new KeyValuePair<string, string>("client_secret", _clientSecret),
            new KeyValuePair<string, string>("scope", "https://graph.microsoft.com/.default")
        });

            var response = await _httpClient.PostAsync($"{_authority}/oauth2/v2.0/token", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("Error obtaining access token.");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var tokenResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
            return tokenResponse.GetProperty("access_token").GetString();
        }

        public async Task<(Application? app, string? clientSecret)> CreateAppRegistrationAsync(string displayName, List<ApiAccess> apis)
        {
            try
            {
                var accessToken = await GetAccessTokenAsync();

                // Step 1: Create the app registration
                var appRegistrationPayload = new
                {
                    displayName = displayName,
                    requiredResourceAccess = apis.Select(api => new
                    {
                        resourceAppId = api.ApiAppId.ToString(),
                        resourceAccess = api.Roles.Select(role => new
                        {
                            id = role.RoleId,
                            type = "Role"
                        }).ToArray()
                    }).ToArray()
                };

                var appRegistrationContent = new StringContent(JsonSerializer.Serialize(appRegistrationPayload), Encoding.UTF8, "application/json");
                appRegistrationContent.Headers.Add("Authorization", $"Bearer {accessToken}");

                var appRegistrationResponse = await _httpClient.PostAsync("https://graph.microsoft.com/v1.0/applications", appRegistrationContent);

                if (!appRegistrationResponse.IsSuccessStatusCode)
                {
                    throw new Exception("Error creating app registration.");
                }

                var appRegistrationResponseContent = await appRegistrationResponse.Content.ReadAsStringAsync();
                var createdApp = JsonSerializer.Deserialize<JsonElement>(appRegistrationResponseContent);

                string appId = createdApp.GetProperty("id").GetString();

                // Step 2: Create a client secret (password credential)
                var passwordCredentialPayload = new
                {
                    displayName = "Client Secret",
                    endDateTime = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-ddTHH:mm:ssZ")
                };

                var passwordCredentialContent = new StringContent(JsonSerializer.Serialize(passwordCredentialPayload), Encoding.UTF8, "application/json");
                passwordCredentialContent.Headers.Add("Authorization", $"Bearer {accessToken}");

                var passwordCredentialResponse = await _httpClient.PostAsync($"https://graph.microsoft.com/v1.0/applications/{appId}/addPassword", passwordCredentialContent);

                if (!passwordCredentialResponse.IsSuccessStatusCode)
                {
                    throw new Exception("Error creating client secret.");
                }

                var passwordCredentialResponseContent = await passwordCredentialResponse.Content.ReadAsStringAsync();
                var createdPasswordCredential = JsonSerializer.Deserialize<JsonElement>(passwordCredentialResponseContent);
                var clientSecret = createdPasswordCredential.GetProperty("secretText").GetString();

                return (new Application { DisplayName = displayName, Id = appId }, clientSecret);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating App Registration: {ex.Message}");
                return (null, null);
            }
        }
    }

    public class ApiAccess
    {
        public Guid ApiAppId { get; set; }  // The App ID of the API (GUID)
        public List<ApiRole> Roles { get; set; }  // The list of roles to grant access to
    }

    public class ApiRole
    {
        public Guid RoleId { get; set; }  // The Role ID to grant for the API
    }

    public class Application
    {
        public string DisplayName { get; set; }
        public string Id { get; set; }
    }

}
