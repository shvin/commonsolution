using CoPilotAdmin.Metadata;
using CS.Base.Domain.SaaS;
using CS.Base.Interfaces.SaaS;
using Microsoft.AspNetCore.Mvc;

namespace CoPilotAdmin.Controllers
{
    [Area("Admin")]
    [Route("Admin/Users")]
    public class TenantUsersCompositeAdminController: AdminReadOnlyController<TenantUserWithTenantView>
    {
        private readonly IAdminQueryService _adminQueryService;

        public TenantUsersCompositeAdminController(IAdminQueryService adminQueryService): base(AdminMetadata.TenantUsersComposite)
        {
            _adminQueryService = adminQueryService;
        }

        [HttpGet("")]
        public override IActionResult Index()
        {
            ViewBag.Meta = _meta;
            return View("Admin/Index");
        }
        
        [HttpGet("GridData")]
        public override async Task<IActionResult> GridData()
        {
            var data = await _adminQueryService.GetUsersWithTenantAsync();
            return Json(data);
        }
    }
}
