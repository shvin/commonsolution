using ClaimsCoPilot.Helpers;
using ClaimsCoPilot.Models;
using CS.Base.Domain;
using CS.Services.Analytics.Interfaces;
using CS.Services.Analytics.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Diagnostics;

namespace ClaimsCoPilot.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IKpiService _KpiService;

        public HomeController(IKpiService KpiService, ILogger<HomeController> logger)
        {
            _logger = logger;
            _KpiService = KpiService;
        }
        public IActionResult Index()
        {
            return View();
        }
        public async Task<IActionResult> Index1Async(string tenantId)
        {
            if (string.IsNullOrEmpty(tenantId))
                tenantId = "hiscox"; // TODO: resolve from login/session

            if (!await _KpiService.AnyKpisAsync(tenantId))
            {
                string metricJson = MetricSchemaLoader.SchemaJson("Prompts/ClaimScore.json");

                var kpis = JsonConvert.DeserializeObject<Dictionary<string, KpiDto>>(metricJson);
                foreach (var kvp in kpis!)
                {
                    var uiJson = JsonConvert.SerializeObject(new
                    {
                        tenantId,
                        domain = "Claims",
                        kpiName = kvp.Key,
                        desc = kvp.Value.desc,
                        valueType = kvp.Value.valueType,
                        valueDescription = kvp.Value.valueDescription,
                        notes = kvp.Value.notes,
                        reasoning = kvp.Value.reasoning,
                        isBoolean = kvp.Value.isBoolean
                    });

                    await _KpiService.SeedKpiAsync(tenantId, "system", uiJson);
                }
            }

            return RedirectToAction(
                actionName: "Index",
                controllerName: "Claims",
                routeValues: new { tenantId = tenantId, type = ClaimType.Fnol }
            );
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
