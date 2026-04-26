using CS.Base.Domain.Claim;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Helpers
{
    public static class ClaimScoreMapper
    {
        public static IEnumerable<MetricEntity> ToMetricEntities(
            ClaimScore score,
            string tenantId,
            string sourceEntityPublicId,
            string uploadedBy,
            long timeStamp,
            string source = "LLM:gpt-4o",
            string category = "ClaimMetrics")
        {
            var entities = new List<MetricEntity>();

            void AddEntity(string metricName, string? value, string? notes,
                string? reasoning, IEnumerable<string>? references,
                string? confidenceLabel, double? confidenceValue)
            {
                var entity = MetricEntity.CreateNew(tenantId, sourceEntityPublicId, uploadedBy);
                entity.RowKey = $"{metricName}_{timeStamp}";
                entity.MetricName = metricName;
                entity.Value = value;
                entity.Notes = notes;
                entity.Reasoning = reasoning;
                entity.References = references != null ? string.Join(";", references) : null;
                entity.ConfidenceLabel = confidenceLabel;
                entity.ConfidenceValue = confidenceValue;
                entity.Source = source;
                entity.Category = category;
                entities.Add(entity);
            }

            // Generic handler
            void HandleMetric(string name, MetricField? m)
            {
                if (m == null) return;
                AddEntity(name, m.Value, m.Notes, m.Reasoning,
                    m.References, m.ConfidenceLabel, m.ConfidenceValue);
            }

            void HandleBoolMetric(string name, BooleanMetricField? m)
            {
                if (m == null) return;
                AddEntity(name, m.Value.ToString(), m.Notes, m.Reasoning,
                    m.References, m.ConfidenceLabel, m.ConfidenceValue);
            }

            void HandleFraudMetric(string name, FraudIndicationField? m)
            {
                if (m == null) return;
                AddEntity(name, m.Value.ToString(), m.Notes, m.Reasoning,
                    m.References, m.ConfidenceLabel, m.ConfidenceValue);
            }

            // Map each field
            HandleMetric(nameof(score.PolicyCheck), score.PolicyCheck);
            HandleMetric(nameof(score.LiabilityCheck), score.LiabilityCheck);
            HandleMetric(nameof(score.NextSteps), score.NextSteps);
            HandleMetric(nameof(score.SeverityOfLoss), score.SeverityOfLoss);
            HandleMetric(nameof(score.LossPropensity), score.LossPropensity);
            HandleMetric(nameof(score.LitigationPropensity), score.LitigationPropensity);
            HandleFraudMetric(nameof(score.SIUAlert), score.SIUAlert);
            HandleMetric(nameof(score.ClaimComplexity), score.ClaimComplexity);
            HandleMetric(nameof(score.PolicyCoverageSummary), score.PolicyCoverageSummary);
            HandleBoolMetric(nameof(score.PolicyPeriodCheck), score.PolicyPeriodCheck);
            HandleBoolMetric(nameof(score.InsuredNameMatch), score.InsuredNameMatch);
            HandleBoolMetric(nameof(score.PolicyPremiumPaid), score.PolicyPremiumPaid);
            HandleMetric(nameof(score.WitnessStatementSummary), score.WitnessStatementSummary);
            HandleMetric(nameof(score.AttorneyDemandSummary), score.AttorneyDemandSummary);
            HandleBoolMetric(nameof(score.WitnessAttorneyConsistency), score.WitnessAttorneyConsistency);
            HandleMetric(nameof(score.ClaimedExpensesSummary), score.ClaimedExpensesSummary);
            HandleMetric(nameof(score.UncoveredExpenses), score.UncoveredExpenses);
            HandleMetric(nameof(score.UnrelatedExpenses), score.UnrelatedExpenses);
            HandleMetric(nameof(score.ExpenseDiscrepancies), score.ExpenseDiscrepancies);

            return entities;
        }
    }
}
