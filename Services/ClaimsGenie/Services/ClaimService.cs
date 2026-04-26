using Azure.Data.Tables;
using CS.Base.Domain;
using CS.Base.Domain.Case;
using CS.Base.Domain.Claim;
using CS.Infra.OpenAI.Models;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Helpers;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.ClaimsGenie.Entities;
using CS.Services.ClaimsGenie.Interfaces;
using CS.Services.ClaimsGenie.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using static Azure.Core.HttpHeader;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace CS.Services.ClaimsGenie.Services
{
    public class ClaimService: IClaimService
    {
        private readonly IEntityService<ClaimDocumentEntity> _claimDocumentService;
        private readonly IEntityService<ClaimEntity> _claimService;
        private readonly IEntityService<ClaimFNOLEntity> _claimFnolService;

        private readonly IEntityService<ClaimEstimateLineItemEntity> _claimEstimateLineItemService;
        private readonly IEntityService<ClaimEstimateEntity> _claimEstimateService;

        private readonly IEntityService<ClaimEstimateLineItemValidationResultEntity> _estimateValidationResultService;

        private readonly IEntityService<MetricEntity> _metricEntityService ;

        private readonly ILogger<ClaimService> _logger;
        public ClaimService(
              IEntityService<ClaimDocumentEntity> claimDocumentService
            , IEntityService<ClaimFNOLEntity> claimFnolService
            , IEntityService<ClaimEstimateLineItemValidationResultEntity> estimateValidationResultService
            , IEntityService<ClaimEntity> claimService
            , IEntityService<ClaimEstimateLineItemEntity> claimEstimateLineItemService
            , IEntityService<ClaimEstimateEntity> claimEstimateService
            , IEntityService<MetricEntity> metricEntityService
            , ILogger<ClaimService> logger)
        {
            _claimDocumentService = claimDocumentService;
            _claimService = claimService;
            _claimFnolService = claimFnolService;

            _claimEstimateLineItemService = claimEstimateLineItemService;
            _claimEstimateService = claimEstimateService;

            _estimateValidationResultService = estimateValidationResultService;

            _metricEntityService = metricEntityService;

            _logger = logger;
        }
        public async Task<string> CreateClaimAsync(string saaSTenantId, string createdBy, NewClaimViewModel newClaimViewModel)
        {
            var newClaim = ClaimEntity.CreateNew(saaSTenantId, createdBy);
            newClaim.Source = "Manual";
            /*newClaim.Status = "Extracting";*/
            newClaim.ClaimNumber = newClaimViewModel.ClaimNumber;
            newClaim.InsuredName = newClaimViewModel.InsuredName;
            newClaim.LossAddress = newClaimViewModel.LossAddress;

            await _claimService.UpsertAsync(newClaim);

            _logger.LogInformation($"✔ New claim {newClaim.PublicId} created for tenant {saaSTenantId}");

            return newClaim.PublicId;
        }

        public async Task<string> AttachDocumentToClaimAsync(string saaSTenantId, string claimPublicId, string uploadedBy, string documentName)
        {
            // 1 Link document to claim
            var newClaimDocument = ClaimDocumentEntity.CreateNew(saaSTenantId, claimPublicId, uploadedBy);
            newClaimDocument.FileName = documentName;

            await _claimDocumentService.UpsertAsync(newClaimDocument);

            _logger.LogInformation($"Document {newClaimDocument.PublicId} attached to claim {claimPublicId}");

            return newClaimDocument.PublicId;
        }

        public async Task<string> CreateClaimWithDocumentAsync(
            string saaSTenantId, string uploadedBy, string documentName)
        {
            // 1️ Create claim

            var newClaim = ClaimEntity.CreateNew(saaSTenantId, uploadedBy);
            newClaim.Source = "Uploaded";
            newClaim.Status = "Extracting";

            await _claimService.UpsertAsync(newClaim);

            _logger.LogInformation($"✔ New claim {newClaim.RowKey} created for tenant {saaSTenantId}");

            // 2️ Link document to claim
            var newClaimDocument = ClaimDocumentEntity.CreateNew(saaSTenantId, newClaim.PublicId, uploadedBy);
            newClaimDocument.FileName = documentName;

            await _claimDocumentService.UpsertAsync(newClaimDocument);

            return newClaim.PublicId;

            _logger.LogInformation($"Document {newClaimDocument.RowKey} attached to case {newClaim.RowKey}");
        }
        public async Task<string> CreateClaimWithDocumentsAsync(
            string saaSTenantId, string uploadedBy, List<string> documentNames)
        {
            // 1️ Create case

            var newClaim = ClaimEntity.CreateNew(saaSTenantId, uploadedBy);
            newClaim.Source = "Uploaded";
            newClaim.Status = "Extracting";

            await _claimService.UpsertAsync(newClaim);

            _logger.LogInformation($"✔ New claim {newClaim.RowKey} created for tenant {saaSTenantId}");

            foreach (string docName in documentNames)
            {
                // 2️ Link document to case
                var newClaimDocument = ClaimDocumentEntity.CreateNew(saaSTenantId, newClaim.PublicId, uploadedBy);
                newClaimDocument.FileName = docName;

                await _claimDocumentService.UpsertAsync(newClaimDocument);

                _logger.LogInformation($"Document {newClaimDocument.RowKey} attached to case {newClaim.RowKey}");
            }

            return newClaim.PublicId;
        }
        public async Task<IEnumerable<ClaimEntity>> GetAllClaimsAsync(string saaSTenantId)
        {
            var allClaims = await _claimService.GetAllAsync(saaSTenantId);
            var specificClaims = allClaims.Where(c => c.PartitionKey == saaSTenantId).ToList();

            return specificClaims.OrderByDescending(e => e.Timestamp);
        }
        public async Task<NewClaimViewModel> GetClaimSummaryAsync(string saaSTenantId, string claimPublicId)
        {
            // Step 1: Retrieve the existing log entry (✅ Use tenant-aware query)

            var existingClaims = await _claimService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == claimPublicId
            );

            var existingClaim = existingClaims.FirstOrDefault();
            if (existingClaim == null)
                throw new InvalidOperationException($"Claim not found with PublicId = {existingClaim}");

            // Step 2: Create CaseDTO

            var claimDto = new NewClaimViewModel
            {
                ClaimNumber = existingClaim.ClaimNumber,
                InsuredName = existingClaim.InsuredName,
                LossAddress = existingClaim.LossAddress
            };

            var claimAttachments = await _claimDocumentService.QueryAsync(
                saaSTenantId,
                log => log.ClaimPublicId == claimPublicId
            );
            if (claimAttachments is not null)
            {
                foreach (ClaimDocumentEntity attachment in claimAttachments)
                {
                    AttachmentDto a = new AttachmentDto();
                    a.FileName = attachment.FileName;
                    a.FilePublicId = attachment.PublicId;
                    a.UploadedOn = attachment.CreatedOn;
                    claimDto.Attachments.Add(a);
                }

            }

            return claimDto;
        }
        public async Task<List<FlattenedLineItem>> CreateClaimEstimateAndLinesAsync(
            string saaSTenantId, string claimNumber, string createdBy, ExtractedEstimate extractedEstimates)
        {
            int slNum = 0;
            var flattenedList = new List<FlattenedLineItem>();
            foreach (var level in extractedEstimates.Estimate)
            {
                // 1 Create claim estimate

                var newEstimate = ClaimEstimateEntity.CreateNew(saaSTenantId, claimNumber, level.Level, level.Section, level.Page, "system");
                /*newEstimate.Level = level.Level;
                newEstimate.Section = level.Section;
                newEstimate.Page = level.Page;*/

                await _claimEstimateService.UpsertAsync(newEstimate);

                //_logger.LogInformation($"✔ New estimate {newEstimate.RowKey} created for tenant {saaSTenantId}.");

                foreach (var item in level.LineItems)
                {
                    // 1 Create claim estimate line item

                    slNum = slNum + 1;
                    var newEstimateLine = ClaimEstimateLineItemEntity.CreateNew(saaSTenantId, newEstimate.RowKey, slNum, item.Category, "system");

                    newEstimateLine.Selector = item.Selector;
                    newEstimateLine.CalculationFactor = item.CalculationFactor;
                    newEstimateLine.Description = item.Description;
                    newEstimateLine.Quantity = item.Quantity;
                    newEstimateLine.RemoveCost = item.RemoveCost;
                    newEstimateLine.ReplaceCost = item.ReplaceCost;
                    newEstimateLine.Tax = item.Tax;
                    newEstimateLine.OverheadAndProfit = item.OverheadAndProfit;
                    newEstimateLine.TotalCost = item.TotalCost;

                    await _claimEstimateLineItemService.UpsertAsync(newEstimateLine);

                    //_logger.LogInformation($"✔ New estimate line item {newEstimateLine.RowKey}.");

                    flattenedList.Add(new FlattenedLineItem
                    {
                        EstimateRowKey = newEstimate.RowKey,
                        Level = level.Level,
                        Section = level.Section,
                        Page = level.Page,
                        SlNo = slNum + 1,
                        EstimateLineItemRowKey = newEstimateLine.RowKey,
                        Category = item.Category,
                        Selector = item.Selector,
                        CalculationFactor = item.CalculationFactor,
                        Description = item.Description,
                        Quantity = item.Quantity,
                        RemoveCost = item.RemoveCost,
                        ReplaceCost = item.ReplaceCost,
                        Tax = item.Tax,
                        OverheadAndProfit = item.OverheadAndProfit,
                        TotalCost = item.TotalCost
                    });
                }
            }

            return flattenedList;
        }
        public async Task UpdateValidationResultInEstimateLineItemAsync(string saaSTenantId, string estimateLineItemRowKey, int itemSerialNumber, string category, ExtractedValidationResult extractedValidationResult, string updatedBy)
        {
            var existingEstimateLine = await _claimEstimateLineItemService.GetAsync(saaSTenantId, estimateLineItemRowKey);

            if (existingEstimateLine == null)
                throw new InvalidOperationException($"Estimate Line item with RowKey {estimateLineItemRowKey} not found");

            // Step 2: Modify the claims

            existingEstimateLine.AIReviewVerdict = extractedValidationResult.FinalVerdict;
            existingEstimateLine.AIReviewSummary = extractedValidationResult.Recommendation;

            // Step 3: Upsert the modified entity

            await _claimEstimateLineItemService.UpsertAsync(existingEstimateLine);
            _logger.LogInformation($"✔ Updated estimate line item {estimateLineItemRowKey} with AI Status.");

            // Step 4: Store the validation result

            var newEstValidResult = ClaimEstimateLineItemValidationResultEntity.CreateNew(saaSTenantId, "system");
            newEstValidResult.Recommendation = extractedValidationResult.Recommendation;
            newEstValidResult.SummaryConclusion = extractedValidationResult.SummaryConclusion;
            newEstValidResult.FinalVerdict = extractedValidationResult.FinalVerdict;
            newEstValidResult.GuidelineReference = extractedValidationResult.GuidelineReference;
            newEstValidResult.ValidationPointsJson = JsonSerializer.Serialize(extractedValidationResult.ValidationPoints);

            newEstValidResult.EstimateLineItemPublicId = existingEstimateLine.PublicId;

            await _estimateValidationResultService.UpsertAsync(newEstValidResult);


            _logger.LogInformation($"✔ Stored estimate line item validation result : {newEstValidResult.RowKey}");
        }
        public async Task<List<FlattenedLineItem>> GetClaimEstimatsAsync(string saaSTenantId, string claimPublicId)
        {
            var flattenedList = new List<FlattenedLineItem>();

            var claimEstimates = 
                await _claimEstimateService.QueryAsync(saaSTenantId, r => r.ClaimPublicId == claimPublicId);

            foreach (ClaimEstimateEntity cEstimate in claimEstimates)
            {
                var claimEstimateLineItems = 
                    await _claimEstimateLineItemService.QueryAsync(
                        saaSTenantId, r => r.EstimateRowKeyId == cEstimate.RowKey && !string.IsNullOrEmpty(r.AIReviewVerdict));

                foreach (ClaimEstimateLineItemEntity cEstimateLineItem in claimEstimateLineItems)
                {
                    flattenedList.Add(new FlattenedLineItem
                    {
                        EstimatePublicKey = cEstimate.PublicId,
                        EstimateRowKey = cEstimate.RowKey,
                        Level = cEstimate.Level,
                        Section = cEstimate.Section,
                        Page = cEstimate.Page,
                        SlNo = cEstimateLineItem.SlNo,
                        EstimateLineItemPublicKey = cEstimateLineItem.PublicId,
                        EstimateLineItemRowKey = cEstimateLineItem.RowKey,
                        Category = cEstimateLineItem.Category,
                        Selector = cEstimateLineItem.Selector,
                        CalculationFactor = cEstimateLineItem.CalculationFactor,
                        Description = cEstimateLineItem.Description,
                        Quantity = cEstimateLineItem.Quantity,
                        RemoveCost = cEstimateLineItem.RemoveCost,
                        ReplaceCost = cEstimateLineItem.ReplaceCost,
                        Tax = cEstimateLineItem.Tax,
                        OverheadAndProfit = cEstimateLineItem.OverheadAndProfit,
                        TotalCost = cEstimateLineItem.TotalCost,
                        AIReviewVerdict = cEstimateLineItem.AIReviewVerdict,
                        AIReviewSummary = cEstimateLineItem.AIReviewSummary
                    });
                }
            }

            return flattenedList;
        }
        public async Task SetClaimToEstimateValidatedAsync(string saaSTenantId, string claimPublicId)
        {
            var claims = await _claimService.QueryAsync(saaSTenantId, r => r.PublicId == claimPublicId);
            var claim = claims.FirstOrDefault();

            if (claim == null)
                throw new InvalidOperationException($"Claim with # {claimPublicId} not found");

            claim.Status = "Estimate Validated";
            await _claimService.UpsertAsync(claim);
        }
        public async Task<ClaimEstimateLineItemValidationResultEntity> GetEstimateLineItemValidationResultAsync(string saaSTenantId, string estimateLineItemPublicId)
        {
            var estimateResults = await _estimateValidationResultService.QueryAsync(saaSTenantId, r => r.EstimateLineItemPublicId == estimateLineItemPublicId);
            var estimateResult = estimateResults.FirstOrDefault();

            if (estimateResult == null)
                throw new InvalidOperationException($"No validation results found for Estimate # {estimateLineItemPublicId}.");

            return estimateResult;
        }
        public async Task<IEnumerable<ClaimFNOLEntity>> GetAllClaimFnolsAsync(string saaSTenantId)
        {
            var allClaimFnols = await _claimFnolService.GetAllAsync(saaSTenantId);
            var specificClaimFnols = allClaimFnols.Where(c => c.PartitionKey == saaSTenantId).ToList();

            return specificClaimFnols.OrderByDescending(e => e.Timestamp);
        }
        public async Task<string> CreateClaimFnolWithDocumentAsync(
            string saaSTenantId, string uploadedBy, string documentName)
        {
            // 1️ Create claim

            var newClaim = ClaimFNOLEntity.CreateNew(saaSTenantId, uploadedBy);
            newClaim.Source = "Uploaded";
            newClaim.Status = "Extracting";

            await _claimFnolService.UpsertAsync(newClaim);

            _logger.LogInformation($"✔ New claim {newClaim.RowKey} created for tenant {saaSTenantId}");

            // 2️ Link document to claim
            var newClaimDocument = ClaimDocumentEntity.CreateNew(saaSTenantId, newClaim.PublicId, uploadedBy);
            newClaimDocument.FileName = documentName;

            await _claimDocumentService.UpsertAsync(newClaimDocument);

            return newClaim.PublicId;

            _logger.LogInformation($"Document {newClaimDocument.RowKey} attached to case {newClaim.RowKey}");
        }
        public async Task<ClaimFNOLEntity> UpdateFNOLAsync(string saaSTenantId, string createdBy, string claimPublicId, FNOLClaimEntity claimFnol)
        {
            // Step 1: Retrieve the existing claim (✅ Using tenant-aware query)

            var existingClaimFnols = await _claimFnolService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == claimPublicId
            );

            var existingClaimFnol = existingClaimFnols.FirstOrDefault();
            if (existingClaimFnol == null)
                throw new InvalidOperationException($"Claim FNOL not found with PublicId = {claimPublicId}");

            // Step 2: Modify the claim

            existingClaimFnol.InsuredName = claimFnol.FullName.Value;
            existingClaimFnol.Company = claimFnol.Company.Value;
            existingClaimFnol.LossAddress = claimFnol.Address.Value;
            existingClaimFnol.PhoneNumber = claimFnol.PhoneNumber.Value;
            existingClaimFnol.EmailAddress = claimFnol.EmailAddress.Value;
            existingClaimFnol.PolicyNumber = claimFnol.PolicyNumber.Value;

            if (claimFnol.DateOfIncident?.Value != null)
            {
                existingClaimFnol.LossDate = DateTime.SpecifyKind(
                    claimFnol.DateOfIncident.Value.Value,  // unwrap nullable
                    DateTimeKind.Utc);
            }

            /*existingClaimFnol.LossDate =
                DateTime.SpecifyKind(claimFnol.DateOfIncident.Value, DateTimeKind.Utc);*/

            existingClaimFnol.PhotosAttached = claimFnol.PhotosAttached;
            existingClaimFnol.InvoiceAttached = claimFnol.InvoiceAttached;
            existingClaimFnol.PoliceReportAttached = claimFnol.PoliceReportAttached;

            existingClaimFnol.ClaimType = claimFnol.ClaimType.Value;
            existingClaimFnol.CoverageCategory = claimFnol.CoverageCategory.Value;

            if (claimFnol.PreferredContactMethod?.Value != null)
                existingClaimFnol.PreferredContactMethod = claimFnol.PreferredContactMethod.Value;

            existingClaimFnol.DeclarationSignature = claimFnol.DeclarationSignature.Value;

            if (claimFnol.DeclarationDate?.Value != null)
            {
                existingClaimFnol.LossDate = DateTime.SpecifyKind(
                    claimFnol.DeclarationDate.Value.Value,  // unwrap nullable
                    DateTimeKind.Utc);
            }

            /*existingClaimFnol.DeclarationDate = 
                DateTime.SpecifyKind(claimFnol.DeclarationDate.Value, DateTimeKind.Utc);*/

            existingClaimFnol.ItemsInvolved = System.Text.Json.JsonSerializer.Serialize(claimFnol.ItemsInvolved);

            existingClaimFnol.Injuries = System.Text.Json.JsonSerializer.Serialize(claimFnol.Injuries);

            existingClaimFnol.Witnesses = JsonSerializer.Serialize(claimFnol.Witnesses);

            existingClaimFnol.Status = "Extracted"; // AI extraction done, data available for analysis

            // Step 3: Upsert the modified entity

            await _claimFnolService.UpsertAsync(existingClaimFnol);

            return existingClaimFnol;
        }        
        public async Task<ClaimFNOLEntity> GetClaimFnolSummaryAsync(string saaSTenantId, string claimPublicId)
        {
            // Step 1: Retrieve the existing log entry (✅ Use tenant-aware query)

            var existingClaims = await _claimFnolService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == claimPublicId
            );

            var existingClaim = existingClaims.FirstOrDefault();
            if (existingClaim == null)
                throw new InvalidOperationException($"Claim not found with PublicId = {existingClaim}");

            return existingClaim;
        }
        public async Task<List<AttachmentDto>> GetClaimFnolDocumentsAsync(string saaSTenantId, string claimPublicId)
        {
            // Step 1: Retrieve the existing log entry (✅ Use tenant-aware query)

            var existingClaims = await _claimFnolService.QueryAsync(
                saaSTenantId,
                log => log.PublicId == claimPublicId
            );

            var existingClaim = existingClaims.FirstOrDefault();
            if (existingClaim == null)
                throw new InvalidOperationException($"Claim not found with PublicId = {existingClaim}");

            var claimAttachments = await _claimDocumentService.QueryAsync(
                saaSTenantId,
                log => log.ClaimPublicId == claimPublicId
            );
            
            List<AttachmentDto> attachmentDtos = new List<AttachmentDto>();

            if (claimAttachments is not null)
            {
                foreach (ClaimDocumentEntity attachment in claimAttachments)
                {
                    AttachmentDto a = new AttachmentDto();
                    a.FileName = attachment.FileName;
                    a.FilePublicId = attachment.PublicId;
                    a.UploadedOn = attachment.CreatedOn;
                    attachmentDtos.Add(a);
                }
                return attachmentDtos;
            }
            else
            {
                return null;
            }
        }
        public async Task<string> AttachDocumentToClaimFnolAsync(string saaSTenantId, string claimPublicId, string uploadedBy, string documentName)
        {
            // 1 Link document to claim
            var newClaimDocument = ClaimDocumentEntity.CreateNew(saaSTenantId, claimPublicId, uploadedBy);
            newClaimDocument.FileName = documentName;

            await _claimDocumentService.UpsertAsync(newClaimDocument);

            _logger.LogInformation($"Document {newClaimDocument.PublicId} attached to claim {claimPublicId}");

            return newClaimDocument.PublicId;
        }

        public async Task<Boolean> StoreClaimMetricsAsync(string saaSTenantId, string createdBy, string claimScoreJson, string sourceEntityPublicId)
        {
            var claimScore = JsonConvert.DeserializeObject<ClaimScore>(claimScoreJson);

            var timeStamp = DateTime.UtcNow.Ticks;
            var metrics = ClaimScoreMapper.ToMetricEntities(
                claimScore, saaSTenantId, sourceEntityPublicId: sourceEntityPublicId, createdBy, timeStamp);

            foreach (var metric in metrics)
            {
                //MetricEntity prevEntity = await GetPreviousMetric(saaSTenantId, metric.MetricName, sourceEntityPublicId);
                var timestamp = DateTime.UtcNow.Ticks;
                await _metricEntityService.UpsertAsync(metric);
                _logger.LogInformation($"✔ New metric entry {metric.RowKey} created for tenant {saaSTenantId}");
            }

            return true;
        }
        private async Task<MetricEntity?> GetPreviousMetric(string tenantId, string metricName, string sourceEntityPublicId)
        {
            string partitionKey = $"{tenantId}_{sourceEntityPublicId}";

            // Query all rows for this metric
            var results = await _metricEntityService.QueryAsync(
                tenantId, m => m.SourceEntityPublicId == sourceEntityPublicId && m.MetricName == metricName);

            // RowKey = $"{metricName}_{timeStamp}"
            return results
                .OrderByDescending(m => m.Timestamp) // newest first
                .FirstOrDefault();
        }

    }
}
