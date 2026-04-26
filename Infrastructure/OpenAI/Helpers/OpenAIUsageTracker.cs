using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.OpenAI;
using CS.Base.Interfaces.Common;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Interfaces.Storage;
using CS.Infra.OpenAI.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Helpers
{
    public class OpenAIUsageTracker : IOpenAIUsageTracker
    {
        private readonly IOpenAICostCalculator _costCalculator;
        //private readonly IOpenAIUsageStore _usageStore;
        //private readonly IOpenAIPayloadStore _payloadStore;
        private readonly IStorageService _blobStorageService;
        private readonly IEntityService<OpenAICostLogEntity> _OAICostLogService;
        private readonly IProcessingUsageTracker _processingUsageTracker;
        private readonly ITenantBalanceService _tenantBalanceService;
        private readonly ITenantWalletService _tenantWalletService;
        public OpenAIUsageTracker(
            IOpenAICostCalculator costCalculator
            , IStorageService blobStorageService
            , IEntityService<OpenAICostLogEntity> OAICostLogService
            , IProcessingUsageTracker processingUsageTracker
            , ITenantWalletService tenantWalletService
            , ITenantBalanceService tenantBalanceService)
        {
            _costCalculator = costCalculator;
            _blobStorageService = blobStorageService;
            _OAICostLogService = OAICostLogService;
            _processingUsageTracker = processingUsageTracker;
            _tenantWalletService = tenantWalletService;
            _tenantBalanceService = tenantBalanceService;
        }

        // -----------------------------
        // NON-STREAMING PATH (existing)
        // -----------------------------
        public async Task TrackAsync(OpenAIUsageContext context)
        {
            var usageDto = OpenAIResponseParser.ParseUsage(context.ResponseBody);
            if (usageDto == null) return;

            var core = new OpenAIUsageCore
            {
                TenantId = context.TenantId!,
                EntityPublicId = context.EntityPublicId!,
                ExecutionId = context.ExecutionId!,
                CommandName = context.CommandName!,
                CorrelationId = context.CorrelationId!,
                Model = context.Model,

                PromptTokens = usageDto.PromptTokens,
                CompletionTokens = usageDto.CompletionTokens,
                CachedPromptTokens = usageDto.PromptDetails.CachedTokens,

                RequestBody = context.RequestBody,
                ResponseBody = context.ResponseBody
            };

            await TrackCoreAsync(core);
        }

        // -----------------------------
        // STREAMING PATH (new)
        // -----------------------------
        public async Task TrackAsync(OpenAIStreamingUsageContext context)
        {
            var core = new OpenAIUsageCore
            {
                TenantId = context.TenantId,
                EntityPublicId = context.EntityPublicId,
                ExecutionId = context.ExecutionId,
                CommandName = context.CommandName,
                CorrelationId = context.CorrelationId,
                Model = context.Model,

                PromptTokens = context.PromptTokens,
                CompletionTokens = context.CompletionTokens,
                CachedPromptTokens = context.CachedPromptTokens
            };

            await TrackCoreAsync(core);
        }

        // -----------------------------
        // 🔑 SINGLE BILLING CORE
        // -----------------------------
        private async Task TrackCoreAsync(OpenAIUsageCore core)
        {
            // 1. Cost calculation
            var cost = _costCalculator.Calculate(
                core.Model,
                new OpenAIUsage
                {
                    PromptTokens = core.PromptTokens,
                    CompletionTokens = core.CompletionTokens,
                    CachedPromptTokens = core.CachedPromptTokens
                });

            // 2. Persist payloads (non-streaming only)
            if (core.RequestBody != null && core.ResponseBody != null)
            {
                var basePath =
                    $"{core.TenantId}/openai-logs/{core.EntityPublicId}/{core.ExecutionId}";

                /*await _blobStorageService.UploadTextAsync(
                    basePath,
                    $"{core.ExecutionId}.Request.json",
                    core.RequestBody);

                await _blobStorageService.UploadTextAsync(
                    basePath,
                    $"{core.ExecutionId}.Response.json",
                    core.ResponseBody);*/
            }

            // 3. Cost log entity
            var entity = OpenAICostLogEntity.CreateNew(
                core.TenantId,
                core.EntityPublicId);

            entity.Model = core.Model;
            entity.ExecutionId = core.ExecutionId;
            entity.CommandName = core.CommandName;
            entity.CorrelationId = core.CorrelationId;

            entity.PromptTokens = core.PromptTokens;
            entity.CompletionTokens = core.CompletionTokens;
            entity.CachedPromptTokens = core.CachedPromptTokens;

            entity.PromptCostUsd = cost.PromptCostUsd;
            entity.CompletionCostUsd = cost.CompletionCostUsd;
            entity.CachedPromptCostUsd = cost.CachedPromptCostUsd;

            await _OAICostLogService.UpsertAsync(entity);

            // 4. Unified processing usage log
            await _processingUsageTracker.TrackAsync(
                new Base.Domain.Common.ProcessingUsageLogDto
                {
                    TenantId = core.TenantId,
                    EntityPublicId = core.EntityPublicId,
                    ExecutionId = core.ExecutionId,
                    CommandName = core.CommandName,
                    Provider = "OpenAI",
                    Operation = core.CommandName,
                    ModelOrService = core.Model,

                    InputUnits = core.PromptTokens,
                    CachedUnits = core.CachedPromptTokens,
                    OutputUnits = core.CompletionTokens,

                    InputUnitsCostUsd = cost.PromptCostUsd,
                    CachedUnitsCostUsd = cost.CachedPromptCostUsd,
                    OutputUnitsCostUsd = cost.CompletionCostUsd
                });

            await _tenantWalletService.DeductFundsAsync(
                core.TenantId,
                cost.PromptCostUsd + cost.CachedPromptCostUsd + cost.CompletionCostUsd, 
                "OpenAI ChatCompletions usage deduction");

            // 5. 🔥 Deduct tokens (single authoritative place)
            await _tenantBalanceService.DeductTokensAsync(
                core.TenantId,
                core.PromptTokens
                + core.CachedPromptTokens
                + core.CompletionTokens);
        }
        public async Task TrackAsync1(OpenAIUsageContext context)
        {
            // 1. Parse usage

            OpenAIUsageDto openAIUsageDto = OpenAIResponseParser.ParseUsage(context.ResponseBody);
            if (openAIUsageDto == null) return;

            // 2. Select calculator
            // 3. Compute cost

            var cost = 
                _costCalculator.Calculate(
                    context.Model, 
                    new OpenAIUsage 
                    { 
                        PromptTokens = openAIUsageDto.PromptTokens,
                        CompletionTokens = openAIUsageDto.CompletionTokens,
                        CachedPromptTokens = openAIUsageDto.PromptDetails.CachedTokens
                    });

            // 4. Persist

            var basePath = $"{context.TenantId}/openai-logs/{context.EntityPublicId}/{context.ExecutionId}";

            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(context.RequestBody)))
            {
                long extractedBytes = ms.Length;
                await _blobStorageService.UploadFileAsync(basePath, $"{context.ExecutionId}.Request.json", ms);
            }
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(context.ResponseBody)))
            {
                long extractedBytes = ms.Length;
                await _blobStorageService.UploadFileAsync(basePath, $"{context.ExecutionId}.Response.json", ms);
            }

            OpenAICostLogEntity oaiCostLogEntity =
                OpenAICostLogEntity.CreateNew(context.TenantId, context.EntityPublicId);
            oaiCostLogEntity.CachedPromptTokens = openAIUsageDto.PromptDetails.CachedTokens;
            oaiCostLogEntity.CachedPromptCostUsd = cost.CachedPromptCostUsd;
            oaiCostLogEntity.CompletionTokens = openAIUsageDto.CompletionTokens;
            oaiCostLogEntity.CompletionCostUsd = cost.CompletionCostUsd;
            oaiCostLogEntity.PromptTokens = openAIUsageDto.PromptTokens;
            oaiCostLogEntity.PromptCostUsd = cost.PromptCostUsd;
            oaiCostLogEntity.Model = context.Model;
            oaiCostLogEntity.RequestBlobUri = context.Endpoint;
            oaiCostLogEntity.RequestBlobUri = $"{basePath}/{context.ExecutionId}.Request.json";
            oaiCostLogEntity.ResponseBlobUri = $"{basePath}/{context.ExecutionId}.Response.json";
            oaiCostLogEntity.EntityPublicId = context.EntityPublicId;
            oaiCostLogEntity.ExecutionId = context.ExecutionId;
            oaiCostLogEntity.CommandName = context.CommandName;
            oaiCostLogEntity.CorrelationId = context.CorrelationId;

            await _OAICostLogService.UpsertAsync(oaiCostLogEntity);

            await _processingUsageTracker.TrackAsync(
                new Base.Domain.Common.ProcessingUsageLogDto 
                {
                    TenantId = context.TenantId,
                    AppName = "",
                    EntityPublicId = context.EntityPublicId,
                    ExecutionId = context.ExecutionId,
                    CommandName = context.CommandName,
                    Provider = "OpenAI",
                    Operation = context.CommandName,
                    ModelOrService = context.Model,
                    InputUnits = openAIUsageDto.PromptTokens,
                    CachedUnits = openAIUsageDto.PromptDetails.CachedTokens,
                    OutputUnits = openAIUsageDto.CompletionTokens,
                    InputUnitsCostUsd = cost.PromptCostUsd,
                    CachedUnitsCostUsd = cost.CachedPromptCostUsd,
                    OutputUnitsCostUsd = cost.CompletionCostUsd,
                    RequestPayloadJson = context.RequestBody,
                    ResponsePayloadJson = context.ResponseBody
                });

                await _tenantBalanceService.DeductTokensAsync(
                    context.TenantId,
                    openAIUsageDto.PromptTokens + openAIUsageDto.PromptDetails.CachedTokens + openAIUsageDto.CompletionTokens);
        }
    }
    internal sealed class OpenAIUsageCore
    {
        public string TenantId { get; init; } = default!;
        public string EntityPublicId { get; init; } = default!;
        public string ExecutionId { get; init; } = default!;
        public string CommandName { get; init; } = default!;
        public string CorrelationId { get; init; } = default!;
        public string Model { get; init; } = default!;

        public int PromptTokens { get; init; }
        public int CompletionTokens { get; init; }
        public int CachedPromptTokens { get; init; }

        // Optional (non-streaming only)
        public string? RequestBody { get; init; }
        public string? ResponseBody { get; init; }
    }

}
