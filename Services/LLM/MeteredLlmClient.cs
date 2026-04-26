using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Billing.Models;
using CS.Base.Domain.Llm.Interfaces;
using CS.Base.Domain.Llm.Models;

namespace LLM
{
    public sealed class MeteredLlmClient : ILlmClient
    {
        private readonly ILlmClient _inner;
        private readonly ITenantBalanceService _balance;
        private readonly IUsageLogger _usage;
        private readonly ITokenEstimator _estimator;
        private readonly ITokenPricingService _pricing;

        public MeteredLlmClient(
            ILlmClient inner,
            ITenantBalanceService balance,
            IUsageLogger usage,
            ITokenEstimator estimator,
            ITokenPricingService pricing)
        {
            _inner = inner; _balance = balance; _usage = usage; _estimator = estimator; _pricing = pricing;
        }

        public async Task<LlmResponse> ChatAsync(LlmRequest req, CancellationToken ct)
        {
            // 1) Estimate before the call
            var estimate = _estimator.EstimateForChat(req.Model, req.SystemPrompt, req.UserPrompt, req.MaxOutputTokens);
            var tenant = await _balance.GetAsync(req.TenantId, ct);

            // 2) Check thresholds & possibly warn/block
            var (softWarn, hardStop) = await _balance.GetThresholdStatusAsync(req.TenantId, estimate, ct);
            if (hardStop && !tenant.OverageEnabled)
                throw new InvalidOperationException("Token quota exhausted. Please top-up or upgrade.");

            // (If softWarn == true) → publish domain event / toast in UI (not shown here)

            // 3) Call the provider
            var resp = await _inner.ChatAsync(req, ct);

            // 4) Compute cost & log usage
            var (inRate, outRate) = _pricing.GetModelRates(req.Model);
            var cost = _pricing.ComputeCostUsd(req.Model, resp.PromptTokens, resp.CompletionTokens);

            await _usage.LogAsync(new UsageLogEntity
            {
                Id = Guid.NewGuid(),
                TenantId = req.TenantId,
                Feature = req.Feature,
                Model = req.Model,
                PromptTokens = resp.PromptTokens,
                CompletionTokens = resp.CompletionTokens,
                UnitCostUsd = (inRate + outRate) / 2m, // optional
                AmountUsd = cost,
                RequestId = resp.ProviderRequestId,
                CreatedUtc = DateTimeOffset.UtcNow,
                MetadataJson = null
            }, ct);

            // 5) Deduct actual tokens (can go negative if overage enabled)
            await _balance.DeductTokensAsync(req.TenantId, resp.PromptTokens + resp.CompletionTokens, ct);

            return resp;
        }
    }
}
