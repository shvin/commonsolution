using CS.Base.Entities.Common;
using CS.Base.Enums;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities.Template
{
    public class TemplatePlanFeatureEntity : BaseTableEntity
    {
        public string TemplatePlanId { get; set; }        
        public string Code { get; set; }
        public string Description { get; set; } = default!;
    }
}
