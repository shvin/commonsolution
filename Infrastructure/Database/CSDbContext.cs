using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using CS.Domain.DBEntities.Integration;
using CS.Domain.DBEntities.ClaimsAssistant;

namespace CS.Infrastructure.Database
{
    public class CSDbContext : DbContext
    {
        public CSDbContext(DbContextOptions<CSDbContext> options) : base(options) { }
        public DbSet<AssessmentContentItem> AssessmentContentItem { get; set; }
        public DbSet<PricingContentItem> PricingContentItem { get; set; }
        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);
            mb.HasDefaultSchema("CS");            
        }
    }
}
