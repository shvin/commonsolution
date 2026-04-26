Here’s a consolidated ASP.NET Core Web API implementation that:
✅ Authorizes users from the SaaS MVC App using Azure AD CIAM
✅ Secures external API calls using OAuth 2.0 Client Credentials Flow
✅ Auto-registers users and external systems on first sign-in
✅ Supports multi-tenancy under a single CIAM tenant

✅ Users:
Authenticate via JWT (from SaaS MVC App)
Automatically registered on first sign-in
Access API endpoints secured by [Authorize(Policy = "UserAccess")]

✅ External Systems:
Authenticate via OAuth 2.0 Client Credentials
Automatically registered on first API call
Access API endpoints secured by [Authorize(Policy = "SystemAccess")]

Microsoft.AspNetCore.Authentication.JwtBearer is a middleware component designed for ASP.NET Core applications. It facilitates JSON Web Token (JWT) authentication, enabling secure authentication for APIs and web services. This package allows you to validate JWT tokens issued by an authentication server, ensuring secure access to your application's resources.

Key Features
Seamless integration with ASP.NET Core applications.
Supports JSON Web Token (JWT) authentication.
Enables secure authentication for APIs and web services.
Flexible configuration options for token validation parameters.
Works with .NET Core 3.0 and newer, as well as .NET Standard 2.1.
How to Use
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Text;

public void ConfigureServices(IServiceCollection services)
{
    services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = "your_issuer",
                ValidAudience = "your_audience",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("your_secret_key"))
            };
        });

    // Other configurations...
}

