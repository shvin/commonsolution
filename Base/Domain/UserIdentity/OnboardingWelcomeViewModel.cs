using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.UserIdentity
{
    public class OnboardingWelcomeViewModel
    {
        public string Status { get; set; } = "back"; // "new" | "back" | "error"
        public string Name { get; set; } = "";
        public string ReturnUrl { get; set; } = "/";
    }
}
