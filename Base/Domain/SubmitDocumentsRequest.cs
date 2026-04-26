using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain
{
    public class SubmitDocumentsRequest
    {
        public string ReferenceId { get; set; } = default!;
        public string EntityPublicId { get; set; } = default!;
        public List<SubmittedDocument> Documents { get; set; } = new();
        public string Action { get; set; } = default!; // AnalyzeEstimate / AnalyzePhotos etc.
    }
    public class SubmittedDocument
    {
        public string Id { get; set; } = default!;
        public string FileName { get; set; } = default!;
    }
}
