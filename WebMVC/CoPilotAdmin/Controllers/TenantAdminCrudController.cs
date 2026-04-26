using CS.Base.Domain.SaaS;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoPilotAdmin.Controllers
{
    public abstract class TenantAdminCrudController<T> : AdminCrudController<T> where T : BaseTableEntity, IAdminEntity, new()
    {
        protected readonly IEntityService<T> _service;
        protected readonly AdminEntityMetadata _meta;

        protected TenantAdminCrudController(IEntityService<T> service, AdminEntityMetadata meta): base(service, meta)
        {
        }

        protected string TenantPartitionKey => "TNT-697E0D14-B835E219";
            //HttpContext.User.FindFirst("tenant_id")!.Value;

        /*public async Task<IActionResult> Index()
        {
            var items = await _service.GetAllAsync(TenantPartitionKey);
            ViewBag.Meta = _meta;
            return View("Admin/Index", items);
        }*/

        public async Task<IActionResult> Edit(string rowKey)
        {
            var entity = await _service.GetAsync(TenantPartitionKey, rowKey);
            ViewBag.Meta = _meta;
            return View("Admin/Edit", entity);
        }

        [HttpPost]
        public async Task<IActionResult> Save(T entity)
        {
            entity.PartitionKey = TenantPartitionKey;

            await _service.UpsertAsync(entity);
            return RedirectToAction(nameof(Index));
        }
    }
}
