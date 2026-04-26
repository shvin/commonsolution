using CS.Common.Options;
using ExpenseTracker.Models;
using ExpenseTracker.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace ExpenseTracker.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ExpenseService _expenseService;
        private readonly AzureOpenAiService _azOpenAiService;

        private readonly AzureSettings _azureSettings;
        private readonly IConfiguration _config;

        public HomeController(AzureOpenAiService azOpenAiService, IConfiguration config, ExpenseService expenseService, ILogger<HomeController> logger)
        {
            _logger = logger;
            _expenseService = expenseService;
            _config = config;
            _azOpenAiService = azOpenAiService;
            _azureSettings = _config.GetSection("Azure").Get<AzureSettings>();
        }

        public IActionResult Index()
        {
            var expenses = _expenseService.GetExpenses();
            return View(expenses);
        }
        [HttpPost]
        public IActionResult AddExpense(Expense expense)
        {
            _expenseService.AddExpense(expense);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult DeleteExpense(int id)
        {
            _expenseService.RemoveExpense(id);
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> GetInsights()
        {
            var expenses = _expenseService.GetExpenses();
            string analysis = await _azOpenAiService.GetExpenseInsightsAsync(expenses);
            return Json(new { message = analysis });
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
