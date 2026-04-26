using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentExtraction
{
    public class DocumentExtractionProgress
    {
        public int TotalBatches { get; set; }
        public int CompletedBatches { get; set; }
        public int CurrentBatchNumber { get; set; }
        public string CurrentStatus { get; set; } = "";
        public double PercentComplete =>
            TotalBatches == 0 ? 0 : (CompletedBatches / (double)TotalBatches) * 100;
    }
}
