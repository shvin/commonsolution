
using CS.WebAPI.Security.Middleware;
using CS.WebAPI.Security.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

namespace CS.WebAPI.Security
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            /* ✅ Users authenticate via JWT tokens from the SaaS MVC app
             * ✅ External systems authenticate using OAuth 2.0 Client Credentials
            */

            // Configure Authentication (Users & Systems)
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    var azureAd = builder.Configuration.GetSection("AzureAd");

                    /* 
                     * 👉 Below code ensures that only tokens from specific Azure AD CIAM instance 
                     * can be used for authentication.
                     */

                    // Specifies the Azure AD CIAM instance that issued the token.
                    options.Authority = $"{azureAd["Instance"]}{azureAd["TenantId"]}/v2.0";
                    // Defines the expected API Client ID.
                    options.Audience = azureAd["ClientId"];
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true, // Ensures tokens come from the expected CIAM tenant.
                        ValidateAudience = true, // Ensures tokens are meant for this API.
                        ValidateLifetime = true, // Ensures the token has not expired.
                        ValidAudience = azureAd["ClientId"] // Sets the API Client ID as the expected audience.
                    };

                    /* NOTE: 
                     * ✔ Token Signature is Validated Automatically
                     * The JWT includes a signature, and ASP.NET Core automatically validates it against 
                     * Azure AD’s public keys. 
                     * These keys are retrieved from Azure AD's JWKS (JSON Web Key Set) 
                     * endpoint dynamically.
                     * can enforce it explicitly using below code:
                     * ValidateIssuerSigningKey = true, // 🔒 Explicitly require signature validation
                     * ValidAudience = azureAd["ClientId"],
                     * IssuerSigningKeyResolver = (token, securityToken, kid, parameters) =>
                     * {
                     * // Fetch the public keys dynamically from Azure AD
                     * var client = new HttpClient();
                     * var keySet = client.GetStringAsync($"{options.Authority}/discovery/v2.0/keys").Result;
                     * return new JsonWebKeySet(keySet).Keys;
                     * }
                     */
                });
            /* 
             * `AddJwtBearer` configuration enables authentication using JWT tokens issued by Azure AD
             * CIAM for both:
             * 󾠮 Users (who authenticate via the SaaS MVC App)
             * 󾠯 External Systems (which authenticate using OAuth 2.0 Client Credentials)
             */

            // Configure Authorization
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("UserAccess", policy =>
                policy.RequireClaim(ClaimTypes.Email)); // Users must have an email claim
                options.AddPolicy("SystemAccess", policy =>
                policy.RequireClaim("azp")); // 'azp' claim represents the Client ID of the external system
            });

            /* 󾠰 Enhanced Rate Limiting (Per User & System)
             * 🔹 Why? Prevent abuse by setting rate limits for:
             * 1. Users (authenticated via JWT)
             * 2. Systems (authenticated via Client ID)
             * 🔹 Result:
             * ✔ Users are limited to 50 API requests per minute.
             * ✔ External systems are limited to 100 API requests per minute.
             */

            // TODO

            // Add Middleware for Auto-Registration
            builder.Services.AddScoped<UserSystemRegistrationMiddleware>();

            builder.Services.AddSingleton<AppRegistrationService>();

            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();
            
            app.UseMiddleware<IpWhitelistMiddleware>(); // ✅ Apply IP Whitelisting

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
