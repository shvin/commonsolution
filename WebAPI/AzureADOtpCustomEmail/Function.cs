using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text;

namespace AzureADOtpCustomEmail;

public class Function
{
    private readonly ILogger<Function> _logger;

    public Function(ILogger<Function> logger)
    {
        _logger = logger;
    }

    [Function("Function")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequest req)
    {
        req.EnableBuffering();

        string body = "";

        using (var reader = new StreamReader(req.Body, Encoding.UTF8, leaveOpen: true))
        {
            body = await reader.ReadToEndAsync();
            req.Body.Position = 0;
        }

        var requestInfo = new
        {
            Timestamp = DateTime.UtcNow,
            Method = req.Method,
            Url = $"{req.Scheme}://{req.Host}{req.Path}{req.QueryString}",
            Path = req.Path.ToString(),
            Query = req.Query.ToDictionary(q => q.Key, q => q.Value.ToString()),
            Headers = req.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            ClientIP = req.HttpContext?.Connection?.RemoteIpAddress?.ToString(),
            Body = body
        };

        string logJson = JsonSerializer.Serialize(requestInfo, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        _logger.LogInformation("HTTP Request Debug Info:\n{Request}", logJson);

        return new OkObjectResult(new
        {
            status = "received",
            timestamp = DateTime.UtcNow
        });
    }
}