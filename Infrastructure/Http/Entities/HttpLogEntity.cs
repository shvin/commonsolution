using CS.Base.Enums;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.Http.Entities
{
    public class HttpLogEntity : BaseTableEntity
    {
        public HttpMethodType Method { get; set; } = default!;
        public string Url { get; set; } = default!;
        public int StatusCode { get; set; }
        public string? RequestPayload { get; set; }
        public string? ResponseBody { get; set; }
        public string? ErrorMessage { get; set; }
        public string? DurationMs { get; set; }
    }
}
