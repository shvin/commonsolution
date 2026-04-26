using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Http
{
    public class CSHttpResponse
    {
        public Boolean IsSuccessfull { get; set; } = true;
        public int? StatusCode { get; set; }
        public string ErrorSource { get; set; } = string.Empty;
        public string ErrorDescription { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string ResponseHeaders { get; set; } = string.Empty;
    }
    public enum CSHttpClientErrorType
    {
        UnknownError
    }
}
