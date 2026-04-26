using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Entities.Common
{
    public class BaseEntity
    {
        public int Id { get; set; } // Primary Key
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
        public string CreatedBy { get; set; } = "System";
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;
        public string ModifiedBy { get; set; } = "System";
    }
}
