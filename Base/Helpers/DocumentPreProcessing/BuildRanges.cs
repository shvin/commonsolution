using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.DocumentPreProcessing
{
    public static class BuildRanges
    {
        public static DocumentRanges<T> Run<T>(IReadOnlyList<T> items, int excerptSize)
        {
            var result = new DocumentRanges<T>();

            int total = items.Count;

            if (total == 0)
                return result;

            /*int firstCount = Math.Min(excerptSize, total);

            result.First = items.Take(firstCount).ToList();*/

            // FIRST excerpt (only if large enough)
            if (total > excerptSize)
            {
                result.First = items
                    .Take(excerptSize)
                    .ToList();
            }

            // Only create LAST + CORE if document is large enough
            /*if (total > excerptSize * 2)
            {
                result.Last = items.TakeLast(excerptSize).ToList();

                result.Core = items
                    .Skip(excerptSize)
                    .Take(total - excerptSize * 2)
                    .ToList();
            }*/

            // LAST excerpt (only if large enough for both)
            if (total > excerptSize * 2)
            {
                result.Last = items
                    .TakeLast(excerptSize)
                    .ToList();
            }

            // CORE is ALWAYS entire document
            result.Core = items.ToList();

            return result;
        }
    }
}
