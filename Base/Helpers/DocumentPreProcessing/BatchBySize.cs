using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.DocumentPreProcessing
{
    public class BatchBySize
    {
        public static List<List<T>> Run<T>(IReadOnlyList<T> items, int batchSize)
        {
            var batches = new List<List<T>>();

            for (int i = 0; i < items.Count; i += batchSize)
            {
                batches.Add(items.Skip(i).Take(batchSize).ToList());
            }

            return batches;
        }

    }
}
