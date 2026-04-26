using Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SignalRClient.Helpers;
using SignalRClient.Models;
using SignalRClient.Services;
using System.Diagnostics;

namespace SignalRClient.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _config;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IUserContextService _userContextService;

        public HomeController(ILogger<HomeController> logger, IConfiguration config, IHttpContextAccessor httpContextAccessor, IUserContextService userContextService)
        {
            _logger = logger;
            _config = config;
            _httpContextAccessor = httpContextAccessor;
            _userContextService = userContextService;
        }

        public IActionResult Index()
        {
            ViewBag.UserId = _userContextService.GetOrCreateUserId();
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> TriggerAction([FromForm] string connectionId)
        {
            var userId = _userContextService.GetOrCreateUserId();

            var message = new UserActionMessage
            {
                UserId = userId,
                ConnectionId = connectionId,
                Action = "SendEmail",
                Payload = "some-data"
            };

            // Send to queue or storage for Worker to pick up
            await ServiceBusQueueHelper.EnqueueAsync(message);

            return RedirectToAction("Progress"); // Not View/Redirect — JS handles it
        }
        public IActionResult Progress()
        {
            var userId = _userContextService.GetOrCreateUserId();
            ViewBag.UserId = userId; // 👈 only passed to view, not in URL

            return View();
        }
        [HttpGet]
        public async Task<IActionResult> SendTest([FromServices] IHubContext<SignalRHub> hubContext)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId != null)
            {
                await hubContext.Clients.Group(userId).SendAsync("ReceiveProgress", "🔄 Test progress update!");
            }

            return Ok();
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
