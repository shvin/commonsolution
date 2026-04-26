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
using CS.Domain.DBEntities.ClaimsManager;

namespace CS.Infrastructure.Database
{
    public class CMDbContext : DbContext
    {
        public CMDbContext(DbContextOptions<CMDbContext> options) : base(options) { }
        public DbSet<TranscriptionRequest> TranscriptionRequest { get; set; }
        public DbSet<TranscriptionResponse> TranscriptionResponse { get; set; }
        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);
            mb.HasDefaultSchema("dbo");
            //mb.Entity<TranscriptionResponse>().HasNoKey();
            //mb.Entity<TranscriptionRequest>().HasNoKey();
        }
    }
}
