using LegalCoPilot.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.MicrosoftOffice
{
	public interface IDocumentService
	{
		byte[] GenerateTrackedDocument(
			Stream originalDocxStream, 
			List<DocumentTreeNodeVm> updatedFrontendClauses, 
			string authorName);
	}
}
