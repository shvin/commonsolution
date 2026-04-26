using CS.WebMVC.Shared.UI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.UI.Helpers
{
    public sealed class SidebarMenuFilter : IAsyncActionFilter
    {
        private readonly SidebarMenuConfig _config;
        private readonly SidebarMenuFactory _factory;

        public SidebarMenuFilter(
            SidebarMenuConfig config,
            SidebarMenuFactory factory)
        {
            _config = config;
            _factory = factory;
        }

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var http = context.HttpContext;

            var caseId = http.Request.RouteValues.TryGetValue("casePublicId", out var v)
                ? v?.ToString()
                : null;

            var menu = _factory.Build(_config, http, caseId);

            if (context.Controller is Controller controller)
            {
                controller.ViewBag.SidebarMenu = menu;
            }

            await next();
        }
    }
}
