using CS.Base.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Http
{
    public class CSHttpRequest
    {
        public CSHttpRequestAuthZType AuthZType { get; set; } = CSHttpRequestAuthZType.None;
        public HttpMethodType MethodType { get; set; } = HttpMethodType.GET;
        public string Url { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public Dictionary<string, string> QueryParameters { get; set; } = new Dictionary<string, string>();
        public string Token { get; set; } = string.Empty;
        public Dictionary<string, string> Headers { get; set; } = new();
    }
    public enum CSHttpRequestAuthZType
    {
        None,
        BearerToken
    }
}
