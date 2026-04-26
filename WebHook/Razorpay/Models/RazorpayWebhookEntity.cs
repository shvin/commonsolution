using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;

namespace CS.Services.Payments.Entities
{
    public class RazorpayWebhookEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string? RefrenceEntityPublicId { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty; // raw JSON
        public string Signature { get; set; } = string.Empty;
        public string PaymentId { get; set; } = string.Empty;
        public string OrderId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        public RazorpayWebhookEntity() { }

        public static RazorpayWebhookEntity CreateNew(string eventType, string payload, string signature, string? orderId = null, string? paymentId = null, string? status = null)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("RAZ");

            var entity = new RazorpayWebhookEntity
            {
                PublicId = publicId,
                CreatedBy = "RazorpayWebhook",
                CreatedOn = DateTime.UtcNow,
                EventType = eventType,
                Payload = payload,
                Signature = signature ?? string.Empty,
                OrderId = orderId ?? string.Empty,
                PaymentId = paymentId ?? string.Empty,
                Status = status ?? string.Empty
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: "Razorpay", publicId: publicId);

            return entity;
        }
    }
}
