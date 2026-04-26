using Azure.Data.Tables;
using CS.Base.Domain;
using CS.Base.Domain.Billing;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Payments;
using CS.Base.Interfaces.Payments;
using CS.Common;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Payments.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph.Models;
using Payments.Entities;
using Payments.Helpers;
using Razorpay.Api;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Payments.Services
{
    public class TenantPaymentService : ITenantPaymentService
    {
        private readonly IEntityService<TenantPaymentEntity> _tenantPaymentsEntityService;
        private readonly IEntityService<RazorpayWebhookEntity> _razorpayWebhookEntityService;
        private readonly ITenantWalletService _tenantWalletService;
        private readonly IEntityService<TenantUsageLedgerEntity> _usageLedgerService;
        private readonly ITenantBalanceService _tenantBalanceService;
        private readonly RazorpayClient _razorpayClient;
        private readonly ILogger<TenantPaymentService> _logger;
        public TenantPaymentService(
            IEntityService<TenantPaymentEntity> tenantPaymentsEntityService
            , IEntityService<RazorpayWebhookEntity> razorpayWebhookEntityService
            , ITenantWalletService tenantWalletService
            , IEntityService<TenantUsageLedgerEntity> usageLedgerService
            , RazorpayClient razorpayClient
            , ITenantBalanceService tenantBalanceService
            , ILogger<TenantPaymentService> logger)
        {
            _tenantPaymentsEntityService = tenantPaymentsEntityService;
            _razorpayWebhookEntityService = razorpayWebhookEntityService;
            _tenantWalletService = tenantWalletService;
            _usageLedgerService = usageLedgerService;
            _razorpayClient = razorpayClient;
            _tenantBalanceService = tenantBalanceService;
            _logger = logger;
        }
        public async Task<PaymentOrderDto> CreateOrderAsync(string BuName, string tenantId, int amount, AuthenticatedUserInfo user)
        {
            string x = Utilities.GenerateRandomAlphaNumeric(10);
            // Generate a meaningful receipt for traceability
            var receipt = $"{tenantId}:{x}";

            // ✅ Create or reuse Razorpay Customer
            string customerId = await GetsertRazorpayCustomerAsync(
                tenantId,
                user.Name,
                user.Email,
                ""
            );

            var options = new Dictionary<string, object>
            {
                { "amount", amount * 100 }, // paise
                { "currency", "INR" },
                { "receipt", receipt },
                { "payment_capture", 1 },
                { "customer_id", customerId } // ✅ attach customer
            };

            Order order = _razorpayClient.Order.Create(options);

            // Create entity for DB
            var entity = new TenantPaymentEntity(
                tenantId,
                BuName,
                order["id"].ToString(),
                amount * 100,
                "INR",
                receipt
            );

            await _tenantPaymentsEntityService.UpsertAsync(entity);

            // ✅ Return the data frontend needs
            return new PaymentOrderDto
            {
                OrderId = order["id"].ToString(),
                CustomerId = customerId,
                Amount = amount,
                Currency = "INR"
            };
        }
        public async Task<PaymentVerificationResult> VerifyPaymentAsync(PaymentVerification payload, string secret)
        {
            // 1️⃣ Verify Razorpay signature
            string text = payload.OrderId + "|" + payload.PaymentId;
            using var hmac = new System.Security.Cryptography.HMACSHA256(
                System.Text.Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text));
            var generatedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();

            bool verified = generatedSignature == payload.Signature;

            // 2️⃣ Find and update payment entity
            // Update entity status
            var query = 
                await _tenantPaymentsEntityService.QueryAsync(x => x.RazorpayOrderId == payload.OrderId);
            var entity = query.FirstOrDefault();

            if (entity != null)
            {
                entity.RazorpayPaymentId = payload.PaymentId;
                entity.RazorpaySignature = payload.Signature;
                entity.Status = verified ? "verified" : "failed";
                entity.UpdatedOn = DateTime.UtcNow;
                entity.UpdatedBy = "PaymentService";

                await _tenantPaymentsEntityService.UpsertAsync(entity);
            }

            var result = new PaymentVerificationResult
            {
                Status = (generatedSignature == payload.Signature) ? "success" : "failed",
                Message = generatedSignature == payload.Signature
                            ? "✅ Payment signature verified"
                            : "❌ Invalid signature",
                                PaymentId = payload.PaymentId
                            };

            // 3️⃣ If verified, generate invoice

            if (verified && entity != null)
            {
                try
                {
                    var payment = _razorpayClient.Payment.Fetch(payload.PaymentId);
                    var customerId = payment["customer_id"]?.ToString();

                    if (!string.IsNullOrEmpty(customerId) && payment["status"].ToString() == "captured")
                    {
                        var invoiceOptions = new Dictionary<string, object>
                        {
                            { "type", "invoice" },
                            { "customer_id", customerId },
                            { "description", $"Wallet Recharge - {entity.AppName}" },
                            {
                                "line_items",
                                new List<Dictionary<string, object>>
                                {
                                    new()
                                    {
                                        { "name", $"{entity.AppName} Wallet Credit" },
                                        { "amount", payment["amount"] }, // in paise
                                        { "currency", "INR" },
                                        { "quantity", 1 }
                                    }
                                }
                            },
                            { "sms_notify", 0 },
                            { "email_notify", 1 },
                            { "receipt", entity.RazorpayOrderId },
                            { "date", DateTimeOffset.UtcNow.ToUnixTimeSeconds() }
                        };

                        var invoice = _razorpayClient.Invoice.Create(invoiceOptions);
                       
                        entity.RazorpayInvoiceId = invoice["id"].ToString();
                        entity.InvoiceUrl = invoice["short_url"]?.ToString();
                        entity.Status = "Paid";
                        await _tenantPaymentsEntityService.UpsertAsync(entity);

                        result.Message += $" 🧾 Invoice generated ({invoice["id"]})";
                    }
                    else
                    {
                        _logger.LogWarning($"⚠️ Invoice not created — either customer not linked or payment not captured for {payload.PaymentId}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"❌ Failed to generate invoice for {payload.PaymentId}");
                }
            }

            return result;
        }
        public async Task<string?> GenerateInvoiceForPaymentAsync(TenantPaymentEntity paymentEntity)
        {
            try
            {
                // 1️⃣ Fetch payment details from Razorpay
                var payment = _razorpayClient.Payment.Fetch(paymentEntity.RazorpayPaymentId);

                // 2️⃣ Verify that payment is captured and linked to a customer
                if (payment["status"].ToString() != "captured")
                {
                    _logger.LogWarning($"Payment {paymentEntity.RazorpayPaymentId} not captured, skipping invoice generation.");
                    return null;
                }

                var customerId = payment["customer_id"]?.ToString();
                if (string.IsNullOrEmpty(customerId))
                {
                    _logger.LogWarning($"Payment {paymentEntity.RazorpayPaymentId} has no linked customer.");
                    return null;
                }

                // 3️⃣ Prepare invoice creation payload
                var invoiceOptions = new Dictionary<string, object>
                {
                    { "type", "invoice" },
                    { "customer_id", customerId },
                    { "description", $"Wallet Recharge - {paymentEntity.AppName}" },
                    {
                        "line_items",
                        new List<Dictionary<string, object>>
                        {
                            new()
                            {
                                { "name", $"{paymentEntity.AppName} Wallet Credit" },
                                { "amount", payment["amount"] }, // in paise
                                { "currency", "INR" },
                                { "quantity", 1 }
                            }
                        }
                    },
                    { "email", payment["email"] },
                    { "sms_notify", 0 },
                    { "email_notify", 1 },
                    { "receipt", paymentEntity.RazorpayOrderId },
                    { "reference_id", paymentEntity.RazorpayPaymentId },
                    { "date", DateTimeOffset.UtcNow.ToUnixTimeSeconds() }
                };

                // 4️⃣ Create invoice
                var invoice = _razorpayClient.Invoice.Create(invoiceOptions);

                // 5️⃣ Store Invoice ID in your DB
                paymentEntity.RazorpayInvoiceId = invoice["id"].ToString();
                paymentEntity.InvoiceUrl = invoice["short_url"]?.ToString();

                await _tenantPaymentsEntityService.UpsertAsync(paymentEntity);

                _logger.LogInformation($"✅ Invoice generated for payment {paymentEntity.RazorpayPaymentId}: {paymentEntity.RazorpayInvoiceId}");

                return paymentEntity.RazorpayInvoiceId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Error generating invoice for payment {paymentEntity.RazorpayPaymentId}");
                return null;
            }
        }
        public async Task HandleWebhookAsync(string jsonBody, string signature, string secret)
        {
            // Verify Razorpay signature
            using var hmac = new System.Security.Cryptography.HMACSHA256(
                System.Text.Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(jsonBody));
            var generatedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();

            if (generatedSignature != signature.ToLower())
                throw new UnauthorizedAccessException("Invalid Razorpay webhook signature");

            // Parse payload
            var jsonDoc = JsonDocument.Parse(jsonBody);
            var root = jsonDoc.RootElement;

            var eventType = root.GetProperty("event").GetString() ?? "unknown";

            // Razorpay sends nested payload, e.g. payload.payment.entity
            string orderId = root.GetProperty("payload").GetProperty("payment")
                .GetProperty("entity").GetProperty("order_id").GetString() ?? "";
            string paymentId = root.GetProperty("payload").GetProperty("payment")
                .GetProperty("entity").GetProperty("id").GetString() ?? "";
            string status = root.GetProperty("payload").GetProperty("payment")
                .GetProperty("entity").GetProperty("status").GetString() ?? "unknown";

            // Lookup in Table Storage
            var query = await _tenantPaymentsEntityService.QueryAsync(x => x.RazorpayOrderId == orderId);
            var entity = query.FirstOrDefault();

            if (entity != null)
            {
                entity.RazorpayPaymentId = paymentId;
                entity.Status = status; // captured, failed, refunded
                entity.UpdatedOn = DateTime.UtcNow;
                entity.UpdatedBy = "RazorpayWebhook";

                await _tenantPaymentsEntityService.UpsertAsync(entity);
            }
        }
        public async Task<BillingOverviewDto> GetBillingOverviewAsync(string tenantId)
        {
            var wallet = await GetBalanceAsync(tenantId);
            var payments = await ListTenantPaymentsAsync(tenantId);

            return new BillingOverviewDto
            {
                Wallet = wallet,
                Payments = payments
            };
        }
        public async Task<IEnumerable<TenantPaymentDto>> ListTenantPaymentsAsync(string tenantId)
        {
            var allPayments = await _tenantPaymentsEntityService.GetAllAsync(tenantId);
            var tenantPayments = allPayments.Where(c => c.PartitionKey == tenantId).ToList();

            var listTenantPaymentDto = tenantPayments.Select(e => e.ToDto()).ToList();

            return listTenantPaymentDto.OrderByDescending(e => e.CreatedOn);
        }
        public async Task UpdateWalletOnPaymentVerifiedAsync(string tenantId, double amount, string paymentId)
        {
            await _tenantWalletService.AddFundsAsync(tenantId, amount);
        }
        public async Task AddFreeCreditsAsync(string tenantId, string appName, int amount, string source = "System", string? notes = null)
        {
            await _tenantWalletService.AddFundsAsync(tenantId, amount);

            // 🧾 Also log a “payment” row so it shows in Billing history
            var newtTenantPaymentsEntity = new TenantPaymentEntity(tenantId, appName, "FREE_INIT", amount, "INR", "FREE_INIT");

            newtTenantPaymentsEntity.Status = "Credited";
            newtTenantPaymentsEntity.RazorpayInvoiceId = null;
            newtTenantPaymentsEntity.InvoiceUrl = null;
            newtTenantPaymentsEntity.CreatedBy = source;
            newtTenantPaymentsEntity.Notes = notes ?? "Initial Free Credits";

            await _tenantPaymentsEntityService.UpsertAsync(newtTenantPaymentsEntity);

            _logger.LogInformation($"🎁 Added {amount} free credits to wallet for tenant {tenantId}");
        }
        public async Task<Boolean> LogFreeCreditsPaymentsAsync(string tenantId, string appName, int amount, long creditedTokens, string source = "System", string? notes = null)
        {
            var newtTenantPaymentsEntity = new TenantPaymentEntity(tenantId, appName, "FREE_INIT", amount, "INR", "FREE_INIT");

            newtTenantPaymentsEntity.Status = "Credited";
            newtTenantPaymentsEntity.CreditedTokens = creditedTokens;
            newtTenantPaymentsEntity.RazorpayInvoiceId = null;
            newtTenantPaymentsEntity.InvoiceUrl = null;
            newtTenantPaymentsEntity.CreatedBy = source;
            newtTenantPaymentsEntity.Notes = notes ?? "Initial Free Credits";

            await _tenantPaymentsEntityService.UpsertAsync(newtTenantPaymentsEntity);

            _logger.LogInformation($"Logged payment for tenant {tenantId}");

            return true;
        }
        public async Task<bool> DeductUsageAsync(string tenantId, double amount, string feature, string description, string refId)
        {
            await _tenantWalletService.DeductFundsAsync(tenantId, amount, "reason tbd");

            var usage = new TenantUsageLedgerEntity(tenantId, feature, description, amount, refId);
            await _usageLedgerService.UpsertAsync(usage);
            return true;
        }
        public async Task<TenantWalletDto> GetBalanceAsync(string tenantId)
        {
            return await _tenantWalletService.GetBalanceAsync(tenantId);
        }
        private async Task<string> GetsertRazorpayCustomerAsync(string tenantId, string name, string email, string contact)
        {
            try
            {
                // Check if already stored
                var wallet = await _tenantWalletService.GetAsync(tenantId);

                if (wallet is not null && !string.IsNullOrEmpty(wallet.Data.RazorpayCustomerId))
                    return wallet.Data.RazorpayCustomerId;

                // Create customer

                var options = new Dictionary<string, object>
                {
                    { "name", name },
                    { "email", email },
                    { "contact", contact },
                    { "fail_existing", false }
                };

                var customer = _razorpayClient.Customer.Create(options);
                var customerId = customer["id"].ToString();

                // Store in wallet entity for persistence (or in TenantEntity if preferred)
                if (wallet != null)
                {
                    //wallet.GetType().GetProperty("RazorpayCustomerId")?.SetValue(wallet, customerId);
                    await _tenantWalletService.SetCustomerIdAsync(tenantId, customerId);
                }

                _logger.LogInformation($"✅ Created Razorpay Customer for tenant {tenantId}: {customerId}");
                return customerId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to create Razorpay Customer for tenant {tenantId}");
                throw;
            }
        }
    }
}
