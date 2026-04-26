using GeminiFNOL.Services;
using Microsoft.AspNetCore.Mvc;

namespace GeminiFNOL.Controllers
{
    public class ClaimsController : Controller
    {
        private readonly ClaimService _service;

        public ClaimsController(ClaimService service)
        {
            _service = service;
        }

        // GET: /Claims (History)
        public IActionResult Index()
        {
            var history = _service.GetAll();
            return View(history);
        }

        // GET: /Claims/Create (Upload Form)
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Claims/Create (Handle Upload)
        [HttpPost]
        public async Task<IActionResult> Create(IFormFile document)
        {
            if (document == null || document.Length == 0)
                return View();

            try
            {
                var result = await _service.ProcessClaimAsync(document);
                return RedirectToAction("Details", new { id = result.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Analysis failed: " + ex.Message);
                return View();
            }
        }

        // GET: /Claims/Details/xyz
        public IActionResult Details(string id)
        {
            var record = _service.GetById(id);
            if (record == null) return NotFound();
            return View(record);
        }
    }
}
