using CS.Services.ClaimsGenie.Entities;

namespace ClaimsCoPilot.Models
{
    public class ClaimViewModel
    {
        public string Tenant { get; set; }
        public ClaimType ClaimType { get; set; }
        public string Title { get; set; } = "🧠 Ask your Assistant";
        public bool ShowFnolUpload { get; set; } = false;
        public bool ShowAIQuestions { get; set; } = false;
        public IEnumerable<ClaimFNOLEntity> claimsList { get; set; }
    }
}
