using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WebShell.Services
{
    public interface IWebShellContext
    {
        string GetFullTitle(string? pageTitle);
        string EnvironmentName { get; }
    }
}
