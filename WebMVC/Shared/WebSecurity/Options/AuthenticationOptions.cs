using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.WebSecurity.Options
{
    public class AuthenticationOptions
    {
        public string CookieName { get; set; } = ".MyApp.Auth";
        public int ExpireMinutes { get; set; } = 60;
        public bool SlidingExpiration { get; set; } = true;
    }
}
