using CS.Base.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Common
{
    public class BaseSqlEntity: IAuditEntity
    {
        public int Id { get; set; } // Primary Key

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = "System";
        public DateTime? UpdatedOn { get; set; } = DateTime.UtcNow;
        public string? UpdatedBy { get; set; } = "System";
    }
}
