using CS.Base.Domain.SaaS;
using Microsoft.AspNetCore.Mvc;

namespace CoPilotAdmin.Controllers
{
    public abstract class AdminReadOnlyController<TView> : Controller
    {
        protected readonly AdminEntityMetadata _meta;

        protected AdminReadOnlyController(AdminEntityMetadata meta)
        {
            _meta = meta;
        }

        public virtual IActionResult Index()
        {
            ViewBag.Meta = _meta;
            return View("Admin/Index");
        }

        [HttpGet]
        public abstract Task<IActionResult> GridData();
    }
}
