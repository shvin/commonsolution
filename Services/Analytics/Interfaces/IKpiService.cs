using CS.Base.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Analytics.Interfaces
{
    public interface IKpiService
    {
        Task<bool> AnyKpisAsync(string saaSTenantId);
        Task<string> SeedKpiAsync(string saaSTenantId, string createdBy, string kpi);        
        Task<IEnumerable<KpiDto>> FetchKpisAsync(string saaSTenantId, string domain);
        Task<Boolean> UpsertKpiAsync(string saaSTenantId, KpiDto kpi);
    }
}
