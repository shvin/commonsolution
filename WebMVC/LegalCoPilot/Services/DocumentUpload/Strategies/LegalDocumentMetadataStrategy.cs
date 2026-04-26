using CS.Base.Interfaces.LegalGENIE;
/*using CS.WebMVC.Shared.UI.Services.DocumentUpload.Strategies;*/
using CS.WebMVC.Shared.DocumentUpload;

namespace LegalCoPilot.Services.DocumentUpload.Strategies
{
    public class LegalDocumentMetadataStrategy
    {
        private readonly ILegalCaseService _legalCaseService;

        public LegalDocumentMetadataStrategy(ILegalCaseService legalCaseService)
        {
            _legalCaseService = legalCaseService;
        }

        public async Task SaveMetadataAsync(string tenantId, string casePublicId, string fileName, string uploadedBy)
        {
            await _legalCaseService.AttachDocumentToCaseAsync(tenantId, casePublicId, uploadedBy, fileName);
        }
    }
}
