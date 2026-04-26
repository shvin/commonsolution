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
    public class TemplatePlanFeatureLimitEntity : BaseTableEntity
    {
        public int TemplatePlanFeatureId { get; set; }
        public LimitType LimitType { get; set; }
        public int Value { get; set; }
        public TimeScope TimeScope { get; set; }
    }
}
