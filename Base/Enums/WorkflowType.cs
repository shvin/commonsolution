using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum WorkflowType
    {
        ProvisionTenant,
        Standard,
        Team,
        AnalyzeClaimEstimate,
        ClassifyDocument,
        AnalyzeClaimPhotos,
        CreateCaseFromDocument,
        IndexCaseDiaryEntry,
        CalculateClaimMetrics,
        ClaimNextBestActions,
        ProcessDocument,
        ProcessCaseDocument,
        ProcessCaseDiaryEntry,
        IndexGenericDocument,
        ProcessGenericDocument
    }
    public enum FailureAudience
    {
        Internal,
        Partner
    }

    public enum FailureStatus
    {
        Pending,
        Seen,
        Acknowledged,
        Resolved
    }
}
