using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace CS.WebMVC.Shared.WebShell.Helpers
{
    public static class NavigationIndicatorHelper
    {
        public static string MakeActiveClass(this IUrlHelper urlHelper, string controller, string actions)
        {
            try
            {
                var routeData = urlHelper.ActionContext.RouteData.Values;
                string currentController = routeData["controller"]?.ToString();
                string currentAction = routeData["action"]?.ToString();

                if (string.IsNullOrEmpty(currentController) || string.IsNullOrEmpty(currentAction))
                    return null;

                // 1. Check Controller
                if (!currentController.Equals(controller, StringComparison.OrdinalIgnoreCase))
                    return null;

                // 2. Check Action (Split by comma to allow "Index,Details")
                var acceptedActions = actions.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                if (acceptedActions.Any(a => currentAction.Equals(a, StringComparison.OrdinalIgnoreCase)))
                {
                    return "active";
                }

                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}