using CS.Base.Entities.Common;
using CS.Domain.Enums;
//using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.SaaS
{
    public class TenantUser: BaseEntity
    {
        public string PublicId { get; set; }
        public string Email { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? AzureAdUserId { get; set; }
        public UserType Type { get; set; } = UserType.Member;

        public int TenantId { get; set; }
        public Tenant Tenant { get; set; } = default!;
        /* Not a database column.It’s a navigation property — an EF Core concept
         * that helps working with related entities easily in C# code
         * 🚫 What if you remove this line?
         * in C# code, you can’t access .Tenant.Name, .Tenant.Plan, etc., 
         * without an explicit .Include() in EF queries
         
         * -> With Navigation Property:
         * ----------------------------
         * var user = await dbContext.Users
         * .Include(u => u.Tenant)
         * .FirstOrDefaultAsync(u => u.Email == "abc@xyz.com");
         * Console.WriteLine(user.Tenant.Name);

         * -> Without Navigation Property:
         * * -----------------------------
         *  var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == "abc@xyz.com");
         *  // user.Tenant — ❌ doesn't exist anymore
         *  // you'd need to manually query the tenant:
         *  var tenant = await dbContext.Tenants.FindAsync(user.TenantId);
         */
    }
}
