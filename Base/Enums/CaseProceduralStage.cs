using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Enums
{
    public enum CaseProceduralStage
    {
        // Pre-litigation
        NoticeIssued,
        ReplyAwaited,
        SettlementDiscussion,

        // Filing & admission
        Filed,
        Admitted,
        SummonsIssued,

        // Trial
        Pleadings,
        Evidence,
        CrossExamination,
        Arguments,

        // Judgment
        JudgmentReserved,
        JudgmentPronounced,

        // Post-judgment
        DecreePassed,
        ExecutionFiled,
        ExecutionPending,
        ExecutionCompleted,

        // Appeals
        AppealFiled,
        AppealAdmitted,
        AppealPending,

        // End states
        Settled,
        Withdrawn,
        Dismissed
    }
}
