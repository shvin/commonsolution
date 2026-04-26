using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;
using System.Net.Http.Headers;

namespace CS_WebAPI_Security.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly IConfidentialClientApplication _app;

        public AuthController(IConfiguration config)
        {
            _config = config;

            _app = ConfidentialClientApplicationBuilder.Create(_config["AzureAd:ClientId"])
                .WithClientSecret(_config["AzureAd:ClientSecret"])
                .WithRedirectUri(_config["AzureAd:RedirectUri"])
                .WithAuthority($"{_config["AzureAd:Instance"]}/{_config["AzureAd:TenantId"]}/v2.0")
                .Build();
        }

        /// <summary>
        /// Redirects users to Azure AD CIAM for self-registration.
        /// </summary>
        [HttpGet("register")]
        public IActionResult Register()
        {
            var tenant = _config["AzureAd:Instance"];
            var clientId = _config["AzureAd:ClientId"];
            var tenantId = _config["AzureAd:TenantId"];
            var redirectUri = _config["AzureAd:RedirectUri"];
            var policy = _config["AzureAd:SignUpSignInPolicyId"];
            var authorizationUrl = $"{tenant}/{tenantId}/oauth2/v2.0/authorize" +
            $"?client_id={clientId}" +
           $"&response_type=code" +
           $"&redirect_uri={redirectUri}" +
           $"&scope=openid profile email" +
           $"&prompt=select_account" +
           $"&p={policy}";
            return Redirect(authorizationUrl);
        }


        // 1️⃣ Login: Redirects to Azure AD CIAM
        [HttpPost("login")]
        public IActionResult Login()
        {
            var authUrl = $"{_config["AzureAd:Instance"]}/{_config["AzureAd:TenantId"]}/oauth2/v2.0/authorize" +
                          $"?client_id={_config["AzureAd:ClientId"]}" +
                          $"&response_type=code" +
                          $"&redirect_uri={_config["AzureAd:RedirectUri"]}" +
                          $"&response_mode=query" +
                          $"&scope={string.Join(" ", _config.GetSection("AzureAd:Scopes").Get<string[]>())}";

            return Ok(new { authUrl });
        }

        /// <summary>
        /// Handles the CIAM callback after user registration.
        /// </summary>
        [HttpGet("callback")]
        public async Task<IActionResult> Callback([FromQuery] string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return BadRequest("Authorization code not found.");
            }
            var tokenResponse = await ExchangeCodeForToken(code);
            return Ok(new
            {
                Message = "User registered successfully!",
                Token = tokenResponse
            });
        }
        /// <summary>
        /// Exchanges the authorization code for an access token.
        /// </summary>
        private async Task<string> ExchangeCodeForToken(string code)
        {
            using var httpClient = new HttpClient();
            var tenant = _config["AzureAd:Instance"];
            var tokenUrl = $"{tenant}/oauth2/v2.0/token";
            var values = new Dictionary<string, string>
 {
 { "client_id", _config["AzureAd:ClientId"] },
 { "client_secret", _config["AzureAd:ClientSecret"] },
 { "code", code },
 { "redirect_uri", _config["AzureAd:RedirectUri"] },
 { "grant_type", "authorization_code" }
 };
            var content = new FormUrlEncodedContent(values);
            var response = await httpClient.PostAsync(tokenUrl, content);
            var responseString = await response.Content.ReadAsStringAsync();
            return responseString;
        }

        // 3️⃣ Logout: Clears session
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            var logoutUrl = $"{_config["AzureAd:Instance"]}/{_config["AzureAd:TenantId"]}/oauth2/v2.0/logout" +
                            $"?post_logout_redirect_uri=https://localhost:5001";

            return Ok(new { logoutUrl });
        }
    }
}
