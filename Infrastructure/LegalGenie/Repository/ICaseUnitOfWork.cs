using CS.Infra.Repository.LegalGenie;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.LegalGenie.Repository
{
    public interface ICaseUnitOfWork
    {
        ICaseRepository Cases { get; }
        ICaseRepository CaseProcessingRequests { get; }
        //IHearingRepository Hearings { get; }
        // Add others here as needed:
        // ICaseDocumentRepository Documents { get; }
    }
}
