using Azure.Data.Tables;
using CS.Base.Domain;
using CS.Base.Domain.Case;
using CS.Base.Domain.Claim;
using CS.Infra.OpenAI.Models;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Helpers;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.Analytics.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static Azure.Core.HttpHeader;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace CS.Services.Analytics.Services
{
    public class KpiService: IKpiService
    {
        private readonly IEntityService<KpiMetaDataEntity> _kpiMetaDataEntityService;

        private readonly ILogger<KpiService> _logger;
        public KpiService(
              IEntityService<KpiMetaDataEntity> KpiMetaDataEntityService
            , ILogger<KpiService> logger)
        {
            _kpiMetaDataEntityService = KpiMetaDataEntityService;
            _logger = logger;
        }
        public async Task<bool> AnyKpisAsync(string saaSTenantId)
        {
            var kpiList = await _kpiMetaDataEntityService.GetAllAsync(saaSTenantId);

            if (kpiList.Any())
                return true;
            
            return false;
        }
        public async Task<string> SeedKpiAsync(string saaSTenantId, string createdBy, string kpiJson)
        {
            // Deserialize from UI JSON
            var dto = JsonSerializer.Deserialize<KpiDto>(kpiJson);

            if (dto == null) throw new ArgumentException("Invalid KPI payload");

            var newKey = KpiMetaDataEntity.CreateNew(saaSTenantId, createdBy);

            // Map to entity
            newKey.KpiName = dto.kpiName;
            newKey.Domain = dto.domain;
            newKey.Description = dto.desc;
            newKey.ValueType = dto.valueType;
            newKey.ValueDescription = dto.valueDescription;
            newKey.Notes = dto.notes;
            newKey.Reasoning = dto.reasoning;
            newKey.IsBoolean = dto.isBoolean;

            await _kpiMetaDataEntityService.UpsertAsync(newKey);

            _logger.LogInformation($"✔ New Kpi {newKey.PublicId} created for tenant {saaSTenantId}");

            return newKey.PublicId;
        }

        public async Task<IEnumerable<KpiDto>> FetchKpisAsync(string saaSTenantId, string domain)
        {
            var kpiList = await _kpiMetaDataEntityService.QueryAsync(
                saaSTenantId,
                log => log.Domain == domain
            );

            List<KpiDto> kpiDtoList = new List<KpiDto>();

            if (kpiList == null)
                return [];

            foreach(KpiMetaDataEntity kpi in kpiList)
            {
                kpiDtoList.Add(new KpiDto
                {
                    tenantId = kpi.PartitionKey,
                    domain = kpi.Domain,
                    publicId = kpi.PublicId,
                    desc = kpi.Description,
                    isBoolean = kpi.IsBoolean,
                    kpiName = kpi.KpiName,
                    notes = kpi.Notes,
                    reasoning = kpi.Reasoning,
                    valueDescription = kpi.ValueDescription,
                    valueType = kpi.ValueType
                });
            }

            return kpiDtoList;
        }

        public async Task<Boolean> UpsertKpiAsync(string saaSTenantId, KpiDto kpi)
        {
            var existingKpis = await _kpiMetaDataEntityService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == kpi.publicId
            );

            var existingKpi = existingKpis.FirstOrDefault();
            if (existingKpi == null)
                throw new InvalidOperationException($"KPI not found with PublicId = {kpi.publicId}");

            existingKpi.Description = kpi.desc;
            existingKpi.IsBoolean = kpi.isBoolean;
            existingKpi.KpiName = kpi.kpiName;
            existingKpi.Notes = kpi.notes;
            existingKpi.Reasoning = kpi.reasoning;
            existingKpi.ValueDescription = kpi.valueDescription;
            existingKpi.ValueType = kpi.valueType;

            await _kpiMetaDataEntityService.UpsertAsync(existingKpi);

            return true;
        }
    }
}
