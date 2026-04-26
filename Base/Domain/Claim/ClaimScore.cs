using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CS.Base.Domain.Claim
{
    public class ClaimScore
    {
        // Core claim metrics
        [JsonPropertyName("PolicyCheck")]
        public MetricField PolicyCheck { get; set; }
        
        [JsonPropertyName("LiabilityCheck")]
        public MetricField LiabilityCheck { get; set; }

        [JsonPropertyName("NextSteps")]
        public MetricField NextSteps { get; set; }

        [JsonPropertyName("SeverityOfLoss")]
        public MetricField SeverityOfLoss { get; set; }

        [JsonPropertyName("LossPropensity")]
        public MetricField LossPropensity { get; set; }

        [JsonPropertyName("LitigationPropensity")]
        public MetricField LitigationPropensity { get; set; }

        [JsonPropertyName("SIUAlert")]
        public FraudIndicationField SIUAlert { get; set; }

        [JsonPropertyName("ClaimComplexity")]
        public MetricField ClaimComplexity { get; set; }

        // Policy coverage checks
        [JsonPropertyName("PolicyCoverageSummary")]
        public MetricField PolicyCoverageSummary { get; set; }

        [JsonPropertyName("PolicyPeriodCheck")]
        public BooleanMetricField PolicyPeriodCheck { get; set; }

        [JsonPropertyName("InsuredNameMatch")]
        public BooleanMetricField InsuredNameMatch { get; set; }

        [JsonPropertyName("PolicyPremiumPaid")]
        public BooleanMetricField PolicyPremiumPaid { get; set; }

        // Witness-related
        [JsonPropertyName("WitnessStatementSummary")]
        public MetricField WitnessStatementSummary { get; set; }

        // Attorney & expenses checks
        [JsonPropertyName("AttorneyDemandSummary")]
        public MetricField AttorneyDemandSummary { get; set; }

        [JsonPropertyName("WitnessAttorneyConsistency")]
        public BooleanMetricField WitnessAttorneyConsistency { get; set; }

        [JsonPropertyName("ClaimedExpensesSummary")]
        public MetricField ClaimedExpensesSummary { get; set; }

        [JsonPropertyName("UncoveredExpenses")]
        public MetricField UncoveredExpenses { get; set; }

        [JsonPropertyName("UnrelatedExpenses")]
        public MetricField UnrelatedExpenses { get; set; }

        [JsonPropertyName("ExpenseDiscrepancies")]
        public MetricField ExpenseDiscrepancies { get; set; }
    }

    /// <summary>
    /// Generic metric field (string-based value)
    /// </summary>
    public class MetricField
    {
        [JsonPropertyName("Value")]
        public string Value { get; set; }

        [JsonPropertyName("Notes")]
        public string Notes { get; set; }

        [JsonPropertyName("Reasoning")]
        public string Reasoning { get; set; }

        [JsonPropertyName("References")]
        public List<string> References { get; set; } = new();

        [JsonPropertyName("ConfidenceLabel")]
        public string ConfidenceLabel { get; set; }

        [JsonPropertyName("ConfidenceValue")]
        public double ConfidenceValue { get; set; }
    }

    /// <summary>
    /// Boolean-based metric field
    /// </summary>
    public class BooleanMetricField
    {
        [JsonPropertyName("Value")]
        public bool Value { get; set; }

        [JsonPropertyName("Notes")]
        public string Notes { get; set; }

        [JsonPropertyName("Reasoning")]
        public string Reasoning { get; set; }

        [JsonPropertyName("References")]
        public List<string> References { get; set; } = new();

        [JsonPropertyName("ConfidenceLabel")]
        public string ConfidenceLabel { get; set; }

        [JsonPropertyName("ConfidenceValue")]
        public double ConfidenceValue { get; set; }
    }

    /// <summary>
    /// Special handling for fraud — still boolean, but same structure
    /// </summary>
    public class FraudIndicationField
    {
        [JsonPropertyName("Value")]
        public bool Value { get; set; }

        [JsonPropertyName("Notes")]
        public string Notes { get; set; }

        [JsonPropertyName("Reasoning")]
        public string Reasoning { get; set; }

        [JsonPropertyName("References")]
        public List<string> References { get; set; } = new();

        [JsonPropertyName("ConfidenceLabel")]
        public string ConfidenceLabel { get; set; }

        [JsonPropertyName("ConfidenceValue")]
        public double ConfidenceValue { get; set; }
    }
}