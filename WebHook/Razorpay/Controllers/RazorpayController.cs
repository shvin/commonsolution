using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using Azure.Data.Tables;
using Razorpay.Models;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace Razorpay.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class RazorpayController : ControllerBase
    {
        private readonly ILogger<RazorpayController> _logger;
        private readonly string _webhookSecret;
        private readonly IEntityService<RazorpayWebhookEntity> _razorpayWebhookEntityService;
        public RazorpayController(ILogger<RazorpayController> logger, IConfiguration config, IEntityService<RazorpayWebhookEntity> razorpayWebhookEntityService)
        {
            _logger = logger;
            _razorpayWebhookEntityService = razorpayWebhookEntityService;
            _webhookSecret = "MyWebhookSecret123"; //config["Razorpay:WebhookSecret"] ?? throw new Exception("Webhook secret not configured");
        }

        [HttpPost("logevent")]
        public async Task<IActionResult> HandleWebhook()
        {
            using var reader = new StreamReader(Request.Body);
            var body = await reader.ReadToEndAsync();
            _logger.LogInformation(body);

            var signature = Request.Headers["X-Razorpay-Signature"].ToString();
            if (!VerifySignature(body, signature, _webhookSecret))
            {
                // Log suspicious attempt
                Console.WriteLine($"⚠️ Invalid Razorpay Webhook Signature at {DateTime.UtcNow}");
                return Unauthorized("Invalid signature");
            }

            // Process event safely
            var jsonDoc = JsonDocument.Parse(body);            
            var eventType = jsonDoc.RootElement.GetProperty("event").GetString();
            _logger.LogInformation($"✅ Razorpay Event: {eventType}");

            string paymentId = string.Empty;
            string orderId = string.Empty;
            string status = string.Empty;

            if (jsonDoc.RootElement.TryGetProperty("payload", out var payloadEl) &&
                payloadEl.TryGetProperty("payment", out var paymentEl) &&
                paymentEl.TryGetProperty("entity", out var entityEl))
            {
                if (entityEl.TryGetProperty("id", out var idEl))
                    paymentId = idEl.GetString() ?? string.Empty;

                if (entityEl.TryGetProperty("order_id", out var orderEl))
                    orderId = orderEl.GetString() ?? string.Empty;

                if (entityEl.TryGetProperty("status", out var statusEl))
                    status = statusEl.GetString() ?? string.Empty;
            }

            RazorpayWebhookEntity webhookEntity = RazorpayWebhookEntity.CreateNew(eventType, body, signature, orderId, paymentId, status);
            _logger.LogInformation(JsonConvert.SerializeObject(webhookEntity));

            await _razorpayWebhookEntityService.UpsertAsync(webhookEntity);

            return Ok();
        }

        private bool VerifySignature(string payload, string receivedSignature, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var generatedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();
            return generatedSignature == receivedSignature;
        }
    }
}
