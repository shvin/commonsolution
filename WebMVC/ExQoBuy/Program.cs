using WebShell.Extensions;
using CS.WebMVC.Shared.AuthNAzureAD.Extensions;
using CS.WebMVC.Shared.AuthNAzureAD.Controllers;
using CS.WebMVC.Shared.WebFoundation.Extensions;
using CS.WebMVC.Shared.WebSecurity.Extensions;
using CS.Infrastructure.AzureTableStorage.Extensions;
using CS.Services.SaaS.Extensions;
using CS.Services.Billing.Extensions;
using CS.Services.Payments.Extensions;
using CS.WebMVC.Shared.AuthNAzureAD.Services;
using CS.WebMVC.Shared.AppSidebar.Extensions;
using CS.WebMVC.Shared.AppSidebar.Models;

namespace ExQoBuy
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services
                .AddControllersWithViews()
                .AddApplicationPart(typeof(AccountController).Assembly);

            builder.Services.AddWebShell(options =>
            {
                options.AppName = "ExQoBuy";
                options.PortalName = "Admin Portal";
                options.ThemeColor = "#1e40af"; // your blue theme
            });

            builder.Services.AddAppSidebar(options =>
            {
                // Brand — nothing Claude-specific here
                options.AppName = "Nexus";
                options.AppTagLine = "Dev Portal";
                options.AppIconSvg =
                    "<rect x=\"20\" y=\"50\" width=\"60\" height=\"10\" rx=\"5\" fill=\"white\"/>" +
                    "<rect x=\"45\" y=\"20\" width=\"10\" height=\"60\" rx=\"5\" fill=\"white\"/>" +
                    "<circle cx=\"50\" cy=\"50\" r=\"30\" stroke=\"white\" stroke-width=\"8\" fill=\"none\"/>";

                // Default user — overridden per-request via ViewData
                options.DefaultUserName = "Alex Rivera";
                options.DefaultUserEmail = "alex.rivera@acme.io";
                options.DefaultOrgName = "Acme Engineering";
                options.DefaultUserInitials = "AR";

                // ── Simulated RBAC roles for this app ────────────────────────────────
                // Admin    : full access
                // Developer: dashboard + API keys + webhooks + metrics
                // Analyst  : dashboard + metrics only
                // Viewer   : dashboard only
                options.ShowRoleSwitcher = true;
                options.SimulatedRoles = ["Admin", "Developer", "Analyst", "Viewer"];

                // Nav — totally different structure from claude-poc
                options.NavSections = new List<NavSection>
                {
                    new NavSection
                    {
                        Label = "Overview",
                        Items = new List<NavItem>
                        {
                            new NavItem
                            {
                                Label   = "Dashboard",
                                NavKey  = "dashboard",
                                Href    = "/",
                                IconSvg = "<rect x=\"3\" y=\"3\" width=\"7\" height=\"7\" rx=\"1\" stroke=\"currentColor\" stroke-width=\"1.5\"/>" +
                                          "<rect x=\"14\" y=\"3\" width=\"7\" height=\"7\" rx=\"1\" stroke=\"currentColor\" stroke-width=\"1.5\"/>" +
                                          "<rect x=\"3\" y=\"14\" width=\"7\" height=\"7\" rx=\"1\" stroke=\"currentColor\" stroke-width=\"1.5\"/>" +
                                          "<rect x=\"14\" y=\"14\" width=\"7\" height=\"7\" rx=\"1\" stroke=\"currentColor\" stroke-width=\"1.5\"/>",
                                // Visible to everyone
                            }
                        }
                    },
                    new NavSection
                    {
                        Label = "Developer",
                        Items = new List<NavItem>
                        {
                            new NavItem
                            {
                                Label        = "API Keys",
                                NavKey       = "api-keys",
                                Href         = "/ApiKeys",
                                IconSvg      = "<rect x=\"2\" y=\"7\" width=\"20\" height=\"14\" rx=\"2\" stroke=\"currentColor\" stroke-width=\"1.5\"/>" +
                                               "<path d=\"M16 7V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v2\" stroke=\"currentColor\" stroke-width=\"1.5\"/>" +
                                               "<circle cx=\"12\" cy=\"14\" r=\"2\" stroke=\"currentColor\" stroke-width=\"1.5\"/>",
                                AllowedRoles = ["Admin", "Developer"],   // Admin + Developer
                            },
                            new NavItem
                            {
                                Label        = "Webhooks",
                                NavKey       = "webhooks",
                                Href         = "",
                                IconSvg      = "<path d=\"M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\"/>" +
                                               "<path d=\"M15 3h6v6\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
                                               "<path d=\"M10 14L21 3\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\"/>",
                                AllowedRoles = ["Admin", "Developer"],   // Admin + Developer
                            }
                        }
                    },
                    new NavSection
                    {
                        Label = "Analytics",
                        Items = new List<NavItem>
                        {
                            new NavItem
                            {
                                Label        = "Usage Metrics",
                                NavKey       = "metrics",
                                Href         = "/Metrics",
                                IconSvg      = "<path d=\"M22 12h-4l-3 9L9 3l-3 9H2\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>",
                                AllowedRoles = ["Admin", "Developer", "Analyst"],   // not Viewer
                            },
                            new NavItem
                            {
                                Label        = "Activity Logs",
                                NavKey       = "logs",
                                Href         = "",
                                IconSvg      = "<path d=\"M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linejoin=\"round\"/>" +
                                               "<path d=\"M14 2v6h6M8 13h8M8 17h5\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\"/>",
                                AllowedRoles = ["Admin"],   // Admin only
                            }
                        }
                    },
                    new NavSection
                    {
                        Label = "Settings",
                        Items = new List<NavItem>
                        {
                            new NavItem
                            {
                                Label        = "Configuration",
                                NavKey       = "config",
                                Href         = "",
                                IconSvg      = "<path d=\"M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 0 0 2.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 0 0 1.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 0 0-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 0 0-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 0 0-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 0 0-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 0 0 1.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z\" stroke=\"currentColor\" stroke-width=\"1.5\"/>" +
                                               "<circle cx=\"12\" cy=\"12\" r=\"3\" stroke=\"currentColor\" stroke-width=\"1.5\"/>",
                                AllowedRoles = ["Admin"],   // Admin only
                            }
                        }
                    }
                };
            });

            builder.Services
                .AddWebFoundation()
                .AddWebSecurity(builder.Configuration)
                .AddAzureADExtADAuthentication(builder.Configuration)
                .AddAzureTableStorage(builder.Configuration)
                .AddSaaSCore()
                .AddBilling()
                .AddPayments(builder.Configuration);

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles(); // Handle CSS/JS first (High performance)

            app.UseRouting();

            app.UseAuthentication(); // 1. Identify WHO the user is (Entra ID)

            // 2. ENRICH: Add Internal IDs and update cookie if missing
            app.UseMiddleware<TenantIdEnrichmentMiddleware>();

            app.UseAuthorization(); // 3. Decide WHAT they can do (Using the Internal IDs)

            app.MapControllers();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
