using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Interfaces.DocumentPreProcessing
{
    public interface IBatchGroupingService
    {
        /// <summary>
        /// Creates batch ranges (StartPage, EndPage) based on total pages and batch size.
        /// </summary>
        IReadOnlyList<(int StartPage, int EndPage)> CreateBatches(
            int totalPages,
            int batchSize);
    }
}
