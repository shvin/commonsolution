using CS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Domain.Dto.SaaS
{
    public class TenantUserDTO
    {
        public string Email { get; set; }
        public string? FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; } = string.Empty;
        public UserType Type { get; set; } = UserType.Admin;
    }
}
