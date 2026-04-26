using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain
{
    public class ClaimMetricsResponse
    {
        public MetricDetail? AtFault { get; set; }
        public MetricDetail? NextSteps { get; set; }
        public MetricDetail? SeverityOfLoss { get; set; }
        public MetricDetail? LikelySettlementCost { get; set; }
        public MetricDetail? LitigationPropensity { get; set; }
        public MetricDetail? FraudIndication { get; set; }
        public MetricDetail? ClaimComplexity { get; set; }
        public MetricDetail? PolicyCoverageSummary { get; set; }
        public MetricDetail? PolicyPeriodCheck { get; set; }
        public MetricDetail? InsuredNameMatch { get; set; }
        public MetricDetail? PolicyPremiumPaid { get; set; }

        // Optionals if LLM sometimes sends them
        public MetricDetail? WitnessStatementSummary { get; set; }
        public MetricDetail? AttorneyDemandSummary { get; set; }
        public MetricDetail? WitnessAttorneyConsistency { get; set; }
        public MetricDetail? ClaimedExpensesSummary { get; set; }
        public MetricDetail? UncoveredExpenses { get; set; }
        public MetricDetail? UnrelatedExpenses { get; set; }
        public MetricDetail? ExpenseDiscrepancies { get; set; }
    }
}
