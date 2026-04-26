using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CS.Services.SaaS.Interfaces;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Infrastructure.AzureTableStorage.Helpers;
using CS.Base.Domain.Case;
using CS.Services.SaaS.Entities;
using Microsoft.Extensions.Logging;
using Azure.Data.Tables;
using Azure;
using CS.Base.Interfaces.SaaS;

namespace CS.Services.SaaS.Services
{
    public class FeatureUsageService : IFeatureUsageService
    {
        private readonly IEntityService<UsageLogEntity> _featureUsageService;
        private readonly ILogger<FeatureUsageService> _logger;
        public FeatureUsageService(
            IEntityService<UsageLogEntity> featureUsageService
            , ILogger<FeatureUsageService> logger)
        {
            _featureUsageService = featureUsageService;
            _logger = logger;
        }
        public async Task CreateUsageLogAsync(string saaSTenantId, string featureCode, string userId, CancellationToken cancellationToken = default)
        {
            // Step 1: Retrieve the existing log

            var usageDate = (DateTime.UtcNow.Date);
            var rowKey = $"{featureCode}-{usageDate.ToString("yyyyMMdd")}-ALL";
            
            var existingUsageLog = await _featureUsageService.GetAsync(/*"TNT-6842BA53-7C122D97"*/saaSTenantId, /*"LegalAssist-20250609-ALL"*/rowKey);
            if (existingUsageLog == null)
            {
                var newUsageLog = UsageLogEntity.CreateNew(saaSTenantId, featureCode, usageDate, string.Empty);
                newUsageLog.UsageCount = 1;

                await _featureUsageService.UpsertAsync(newUsageLog);
            }
            else
            {
                existingUsageLog.UsageCount += 1;
                await _featureUsageService.UpsertAsync(existingUsageLog);
            }
        }
        public async Task<int> GetUsageCountAsync(string saaSTenantId, string featureCode, string userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var usageDate = DateTime.UtcNow.Date;
                var rowKey = $"{featureCode}-{usageDate.ToString("yyyyMMdd")}-ALL";

                var existingUsageLog = await _featureUsageService.GetAsync(saaSTenantId, rowKey);
                if (existingUsageLog is not null)
                    return existingUsageLog.UsageCount;
            }
            catch (RequestFailedException ex) when (ex.Status == 404)
            {
                // No usage record yet
                return 0;
            }
            return 0;
        }
    }
}
