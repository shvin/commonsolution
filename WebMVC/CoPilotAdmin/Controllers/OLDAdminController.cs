using CS.Base.Interfaces.SaaS;
using Microsoft.AspNetCore.Mvc;

namespace CoPilotAdmin.Controllers
{
    public class OLDAdminController : Controller
    {
        private readonly IAdminQueryService _adminQueryService;

        public OLDAdminController(
            IAdminQueryService adminQueryService)
        {
            _adminQueryService = adminQueryService;
        }

        [HttpGet]
        public async Task<IActionResult> GridData()
        {
            var data = await _adminQueryService.GetUsersWithTenantAsync();
            return Json(data);
        }
    }
}
