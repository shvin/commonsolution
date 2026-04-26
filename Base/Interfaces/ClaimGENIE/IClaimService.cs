using CS.Base.Domain;
using CS.Base.Domain.Case;
using CS.Base.Domain.Claim;
/*using CS.Services.ClaimsGenie.Entities;
using CS.Services.ClaimsGenie.Models;*/
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.ClaimsGenie
{
    public interface IClaimService
    {
        Task<string> CreateClaimAsync(string saaSTenantId, string createdBy, NewClaimViewModel newClaim);
        Task<string> CreateClaimWithDocumentAsync(string saaSTenantId, string uploadedBy, string documentName);
        Task<string> AttachDocumentToClaimAsync(string saaSTenantId, string claimPublicId, string uploadedBy, string documentName);
        Task<string> CreateClaimWithDocumentsAsync(string saaSTenantId, string uploadedBy, List<string> documentNames);
        //Task<IEnumerable<ClaimEntity>> GetAllClaimsAsync(string saaSTenantId);
        Task<NewClaimViewModel> GetClaimSummaryAsync(string saaSTenantId, string claimPublicId);
        //Task<List<FlattenedLineItem>> CreateClaimEstimateAndLinesAsync(string saaSTenantId, string claimNumber, string createdBy, ExtractedEstimate extractedEstimates);
        //Task UpdateValidationResultInEstimateLineItemAsync(string saaSTenantId, string estimateRowKeyId, int itemSerialNumber, string category, ExtractedValidationResult extractedValidationResult, string updatedBy);
        //Task<List<FlattenedLineItem>> GetClaimEstimatsAsync(string saaSTenantId, string claimPublicId);
        Task SetClaimToEstimateValidatedAsync(string saaSTenantId, string claimPublicId);
        //Task<ClaimEstimateLineItemValidationResultEntity> GetEstimateLineItemValidationResultAsync(string saaSTenantId, string estimateLineItemPublicId);
        //Task<IEnumerable<ClaimFNOLEntity>> GetAllClaimFnolsAsync(string saaSTenantId);
        Task<string> CreateClaimFnolWithDocumentAsync(string saaSTenantId, string uploadedBy, string documentName);
        //Task<ClaimFNOLEntity> UpdateFNOLAsync(string saaSTenantId, string createdBy, string claimPublicId, FNOLClaimEntity claimFnol);
        //Task<ClaimFNOLEntity> GetClaimFnolSummaryAsync(string saaSTenantId, string claimPublicId);
        Task<List<AttachmentDto>> GetClaimFnolDocumentsAsync(string saaSTenantId, string claimPublicId);
        Task<string> AttachDocumentToClaimFnolAsync(string saaSTenantId, string claimPublicId, string uploadedBy, string documentName);
        Task<Boolean> StoreClaimMetricsAsync(string saaSTenantId, string createdBy, string metricsJson, string sourceEntityPublicId);
    }
}
