using Azure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.AzureTableStorage.Models
{
    public class UpsertResult<T> where T : class
    {
        public T Entity { get; set; } = default!;
        public Response Response { get; set; } = default!;
    }
}
