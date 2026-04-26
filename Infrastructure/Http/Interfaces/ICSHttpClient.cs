using CS.Base.Domain.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.Http.Interfaces
{
    public interface ICSHttpClient
    {
        Task<CSHttpResponse> PostJsonAsync(CSHttpRequest request);
        Task<CSHttpResponse> PostJsonWithLoggingAsync(CSHttpRequest csHttpRequest);
        Task<CSHttpResponse> PatchJsonAsync(CSHttpRequest csHttpRequest);
        Task<CSHttpResponse> GetAsync(CSHttpRequest request);
        Task<CSHttpResponse> GetQueryParametersAsync(CSHttpRequest request);
        Task<CSHttpResponse> PutAsync(CSHttpRequest request);
        Task<CSHttpResponse> DeleteAsync(CSHttpRequest request);
    }
}
