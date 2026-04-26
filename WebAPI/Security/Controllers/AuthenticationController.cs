using Microsoft.AspNetCore.Mvc;

namespace CS.WebAPI.Security.Controllers
{
    public class AuthenticationController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
