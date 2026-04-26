using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.AuthNCore.Models
{
    public class CreateUserRequest
    {
        public string Email { get; set; } = default!;
        public string Password { get; set; } = default!;
        public string? Name { get; set; }
    }
}
