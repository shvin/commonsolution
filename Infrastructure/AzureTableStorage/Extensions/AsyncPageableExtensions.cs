using Azure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Extensions
{
    public static class AsyncPageableExtensions
    {
        public static async Task<List<T>> ToListAsync<T>(this AsyncPageable<T> pageable)
        {
            var results = new List<T>();
            await foreach (var item in pageable)
            {
                results.Add(item);
            }
            return results;
        }
    }
}
