using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Billing.Models;
using CS.Services.Billing.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Billing.Services
{
    public class UsagePipeline
    {
        private readonly ITokenNormalizerService _normalizer;
        private readonly ITenantBalanceService _balance;
        private readonly IUsageLogger _logger;

        public UsagePipeline(
            ITokenNormalizerService normalizer,
            ITenantBalanceService balance,
            IUsageLogger logger)
        {
            _normalizer = normalizer;
            _balance = balance;
            _logger = logger;
        }

        public async Task RecordUsageAsync(string saaSTenantId, RawUsageEvent raw, CancellationToken ct)
        {
            int tokens = _normalizer.NormalizeToTokens(raw);
            decimal cost = _normalizer.ComputeCostUsd(raw);

            // Deduct from tenant balance
            await _balance.DeductTokensAsync(raw.TenantId, tokens, ct);

            // Log usage
            await _logger.LogAsync(saaSTenantId, raw, ct);
        }
    }
}
