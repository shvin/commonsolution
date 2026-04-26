using CS.Base.Domain.Case;
using CS.Services.LegalGenie.Entities;

namespace LegalCoPilot.Models
{
    public class CaseViewModel
    {
        public string Tenant { get; set; }
        /*public ClaimType ClaimType { get; set; }*/
        public string Title { get; set; } = "🧠 Ask your Assistant";
        public bool ShowFnolUpload { get; set; } = false;
        public bool ShowAIQuestions { get; set; } = false;
        public IEnumerable<LegalCaseDto> casesList { get; set; }
    }
}
