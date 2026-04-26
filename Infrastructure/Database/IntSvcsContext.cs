using CS.Domain.DBEntities.Integration;
using Microsoft.EntityFrameworkCore;

namespace BC.NetCore.IntegrationServices.Models
{
    public class IntSvcsContext : DbContext
	{
		public IntSvcsContext(DbContextOptions<IntSvcsContext> options) : base(options) { }

        public DbSet<Client> Clients { get; set; }
        public DbSet<Assignment> Assignments { get; set; }
		public DbSet<DocumentContent> DocumentContents { get; set; }

		protected override void OnModelCreating(ModelBuilder mb)
		{
			mb.HasDefaultSchema("intsvcs");
		}
	}
}
