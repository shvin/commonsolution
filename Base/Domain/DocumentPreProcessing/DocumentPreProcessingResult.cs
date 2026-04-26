using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.DocumentPreProcessing
{
    public class DocumentPreProcessingResult
    {
        public IReadOnlyList<DocumentBatch> Batches { get; init; }
        public bool IsSplit { get; init; }
        public int NumberOfBatches => Batches?.Count ?? 0;
    }
}
