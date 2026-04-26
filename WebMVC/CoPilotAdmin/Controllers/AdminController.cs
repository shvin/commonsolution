using CoPilotAdmin.Helpers;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq.Expressions;

namespace CoPilotAdmin.Controllers
{
    //[Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IServiceProvider _services;

        public AdminController(IServiceProvider services)
        {
            _services = services;
        }

        public async Task<IActionResult> Index(string entityKey)
        {
            var def = AdminEntityRegistry.Get(entityKey);
            var meta = def.Metadata;

            // Resolve IEntityService<T> dynamically
            var serviceType = typeof(IEntityService<>).MakeGenericType(def.EntityType);
            dynamic service = _services.GetRequiredService(serviceType);

            IEnumerable<BaseTableEntity> data;

            /*if (meta.IsTenantScoped)
            {
                var tenantKey = User.FindFirst("tenant_id")!.Value;
                data = await service.GetAllAsync(tenantKey);
            }
            else
            {
                data = await service.GetAllAsync(meta.PartitionKey);
            }*/

            var predicate = BuildTruePredicate(def.EntityType);
            data = await service.QueryAcrossTenantsAsync((dynamic)predicate);

            ViewBag.Meta = meta;
            ViewBag.EntityKey = entityKey;

            return View(data);
        }
        private static LambdaExpression BuildTruePredicate(Type entityType)
        {
            var param = Expression.Parameter(entityType, "x");
            var body = Expression.Constant(true);
            return Expression.Lambda(body, param);
        }

    }
}
