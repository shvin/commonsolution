using CS.WebMVC.Shared.UI.Models;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.UI.Helpers
{
    public sealed class SidebarMenuFactory
    {
        public SidebarMenu Build(
            SidebarMenuConfig config,
            HttpContext ctx,
            string? caseId)
        {
            //Console.WriteLine($"SidebarMenuConfig.Sections.Count = {config.Sections.Count}");

            var menu = new SidebarMenu
            {
                AppName = config.AppName,
                AppIcon = config.AppIcon
            };

            foreach (var section in config.Sections)
            {
                if (!IsVisible(section.VisibleWhen, caseId))
                    continue;

                var uiSection = new SidebarSection
                {
                    Header = section.Header
                };

                foreach (var item in section.Items)
                {
                    uiSection.Items.Add(new SidebarItem
                    {
                        Text = item.Text,
                        Icon = item.Icon,
                        Controller = item.Controller,
                        Action = item.Action,
                        ActiveActions = item.Actions,
                        Url = item.Url,
                        Disabled = IsDisabled(item.DisabledWhen, ctx),
                        VisibleWhen = _ => true
                    });
                }

                menu.Sections.Add(uiSection);
            }

            return menu;
        }

        private static bool IsVisible(string? rule, string? caseId) =>
            rule switch
            {
                "HasCaseContext" => !string.IsNullOrEmpty(caseId),
                "NoCaseContext" => string.IsNullOrEmpty(caseId),
                null => true,
                _ => true
            };

        private static bool IsDisabled(string? rule, HttpContext ctx) =>
            rule switch
            {
                "AnonymousOnly" => ctx.User.Identity?.IsAuthenticated == true,
                _ => false
            };
    }
}
