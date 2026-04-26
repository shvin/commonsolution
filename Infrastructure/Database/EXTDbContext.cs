using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CS.Domain.DBEntities.ExternalPortal;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using CS.Domain.DBEntities.Integration;
using CS.Domain.DBEntities.ClaimsAssistant;

namespace CS.Infrastructure.Database
{
    public class EXTDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
    {
        public EXTDbContext(DbContextOptions<EXTDbContext> options) : base(options) { }
        public DbSet<AssessmentContentItem> Inventory { get; set; }
        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);
            mb.HasDefaultSchema("CSEXT");
            
            mb.Entity<ApplicationUser>(entity =>
            {
                entity.ToTable(name: "User");
            });
            mb.Entity<IdentityRole>(entity =>
            {
                entity.ToTable(name: "Role");
            });
            mb.Entity<IdentityUserRole<string>>(entity =>
            {
                entity.ToTable("UserRoles");
            });
            mb.Entity<IdentityUserClaim<string>>(entity =>
            {
                entity.ToTable("UserClaims");
            });
            mb.Entity<IdentityUserLogin<string>>(entity =>
            {
                entity.ToTable("UserLogins");
            });
            mb.Entity<IdentityRoleClaim<string>>(entity =>
            {
                entity.ToTable("RoleClaims");
            });
            mb.Entity<IdentityUserToken<string>>(entity =>
            {
                entity.ToTable("UserTokens");
            });
            mb.Entity<IdentityRole>().HasData(new IdentityRole { Id = "2c5e174e-3b0e-446f-86af-483d56fd7210", Name = Domain.DBEntities.ExternalPortal.Enums.Roles.SuperAdmin.ToString() });
        }
    }
}
