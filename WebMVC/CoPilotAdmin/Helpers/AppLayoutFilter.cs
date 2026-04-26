using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoPilotAdmin.Helpers
{
    public sealed class AppLayoutFilter : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.Controller is Controller controller)
            {
                controller.ViewData["AppTitle"] = "CoPilot Admin";
            }
        }

        public void OnActionExecuted(ActionExecutedContext context) { }
    }
}   
