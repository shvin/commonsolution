using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WebShell.Options;

namespace WebShell.Services
{
    public class WebShellContext : IWebShellContext
    {
        private readonly WebShellOptions _options;
        private readonly IWebHostEnvironment _env;

        public WebShellContext(
            IOptions<WebShellOptions> options,
            IWebHostEnvironment env)
        {
            _options = options.Value;
            _env = env;
        }

        public string EnvironmentName => _env.EnvironmentName;

        public string GetFullTitle(string? pageTitle)
        {
            var baseTitle = string.IsNullOrEmpty(pageTitle)
                ? _options.AppName
                : $"{pageTitle} | {_options.AppName}";

            if (!string.IsNullOrEmpty(_options.PortalName))
                baseTitle += $" - {_options.PortalName}";

            if (_env.IsDevelopment())
                baseTitle += " [DEV]";

            return baseTitle;
        }
    }
}
