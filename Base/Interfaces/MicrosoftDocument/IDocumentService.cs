using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Domain.OpenXML.ViewModel;
using LegalCoPilot.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.MicrosoftDocument
{
    public interface IDocumentService
    {
        DocxAnalysisResult AnalyzeDocxFast(Stream docxStream);
		// Generates a tracked DOCX by comparing the original file against the updated frontend JSON

		byte[] GenerateTrackedDocument(
			Stream originalDocxStream,
			List<DocumentTreeNodeVm> updatedFrontendClauses,
			string authorName);
	}
}
