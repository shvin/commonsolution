using CS.Base.Domain.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.DocumentPreProcessing
{
    public class BuildExcerpts
    {
        public static DocumentExcerpts<T> Run<T>(IReadOnlyList<T> items, int excerptSize)
        {
            var result = new DocumentExcerpts<T>();

            int total = items.Count;

            if (total <= excerptSize)
                return result; // small doc → no excerpts

            result.First = items.Take(excerptSize).ToList();

            if (total > excerptSize * 2)
                result.Last = items.TakeLast(excerptSize).ToList();

            return result;
        }

    }
}
