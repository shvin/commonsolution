using CoPilotAdmin.Metadata;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities;
using Microsoft.AspNetCore.Mvc;

namespace CoPilotAdmin.Controllers
{
    [Area("Admin")]
    public class TenantUsersAdminController : TenantAdminCrudController<TenantUserEntity>
    {
        public TenantUsersAdminController(
            IEntityService<TenantUserEntity> service)
            : base(service, AdminMetadata.TenantUsers)
        {
        }
    }
}
