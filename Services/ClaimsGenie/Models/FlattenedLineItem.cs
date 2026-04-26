using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    public class FlattenedLineItem
    {
        public string EstimatePublicKey { get; set; }
        public string EstimateRowKey { get; set; }
        public string Level { get; set; }
        public string Section { get; set; }
        public int Page { get; set; }
        public string EstimateLineItemPublicKey { get; set; }
        public string EstimateLineItemRowKey { get; set; }
        public int SlNo { get; set; }
        public string Category { get; set; }
        public string Selector { get; set; }
        public string CalculationFactor { get; set; }
        public string Description { get; set; }
        public string Quantity { get; set; }
        public string RemoveCost { get; set; }
        public string ReplaceCost { get; set; }
        public string Tax { get; set; }
        public string OverheadAndProfit { get; set; }
        public string TotalCost { get; set; }
        public string AIReviewVerdict { get; set; } = default!;
        public string AIReviewSummary { get; set; } = default!;
    }
}
