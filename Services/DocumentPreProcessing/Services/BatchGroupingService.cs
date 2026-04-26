using CS.Base.Interfaces.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentPreProcessing.Services
{
    public class BatchGroupingService : IBatchGroupingService
    {
        public IReadOnlyList<(int StartPage, int EndPage)> CreateBatches(int totalPages, int batchSize)
        {
            var result = new List<(int, int)>();

            if (totalPages <= 0 || batchSize <= 0)
                return result;

            int current = 1;

            while (current <= totalPages)
            {
                int start = current;
                int end = Math.Min(current + batchSize - 1, totalPages);

                result.Add((start, end));
                current = end + 1;
            }

            return result;
        }
    }
}
