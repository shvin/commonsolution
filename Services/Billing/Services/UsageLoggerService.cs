using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Billing.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.Billing.Models;

namespace CS.Billing.Services
{
    public class UsageLogger : IUsageLogger
    {
        private readonly IEntityService<UsageLogEntity> _usageLogService;
        private readonly ILogger<UsageLogger> _logger;

        public UsageLogger(IEntityService<UsageLogEntity> usageLogService, ILogger<UsageLogger> logger)
        {
            _usageLogService = usageLogService;
            _logger = logger;
        }

        public async Task LogAsync(string saaSTenantId, RawUsageEvent usage, CancellationToken ct)
        {
            UsageLogEntity usageLogEntity = UsageLogEntity.CreateNew(saaSTenantId, "system");

            usageLogEntity.Feature = usage.Feature;
            usageLogEntity.Model = usage.Model;
            usageLogEntity.PromptTokens = usage.PromptTokens;
            usageLogEntity.CompletionTokens = usage.CompletionTokens;
            usageLogEntity.Timestamp = DateTimeOffset.UtcNow;
            usageLogEntity.CreatedBy = /*usage.RequestedBy ?? */"system";

            await _usageLogService.UpsertAsync(usageLogEntity);
            _logger.LogInformation("Usage logged: {TenantId}, {Feature}, {Tokens} tokens", usageLogEntity.PartitionKey, usageLogEntity.Feature, usageLogEntity.TotalTokens);
        }
    }
}
