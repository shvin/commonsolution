using CS.Base.Domain.SaaS;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CoPilotAdmin.Controllers
{
    public abstract class AdminCrudController<T> : Controller where T : BaseTableEntity, IAdminEntity, new()
    {
        protected readonly IEntityService<T> _service;
        protected readonly AdminEntityMetadata _meta;

        protected AdminCrudController(
            IEntityService<T> service,
            AdminEntityMetadata meta)
        {
            _service = service;
            _meta = meta;
        }

        public async Task<IActionResult> Index()
        {
            /*var items = await _service.GetAllAsync(_meta.PartitionKey);
            return View("Admin/Index", items);*/
            ViewBag.Meta = _meta;
            return View("Admin/Index");
        }

        [HttpGet]
        public async Task<IActionResult> GridData()
        {
            var items = await _service.GetAllAsync("TNT-697E0D14-B835E219");
            return Json(items);
        }

        public IActionResult Create()
            => View("Admin/Edit", new T());

        public async Task<IActionResult> Edit(string rowKey)
        {
            var entity = await _service.GetAsync(_meta.PartitionKey, rowKey);
            return View("Admin/Edit", entity);
        }

        [HttpPost]
        public async Task<IActionResult> Save(T entity)
        {
            entity.PartitionKey = _meta.PartitionKey;

            await _service.UpsertAsync(entity);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string rowKey)
        {
            await _service.DeleteAsync(_meta.PartitionKey, rowKey);
            return RedirectToAction(nameof(Index));
        }
    }
}
