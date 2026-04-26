using CS.Base.Utilities;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.AzureTableStorage.Entities
{
    public class DocumentNodeEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        
        public int OrderIndex { get; set; }

        public string ParentNodePublicId { get; set; }

        public int Level { get; set; }

        public string NodeNumber { get; set; }

        public string Heading { get; set; }

        public string PlainText { get; set; }

        public string OpenXmlFragment { get; set; }

        public bool IsClause { get; set; }
        public static DocumentNodeEntity CreateNew(string saaSTenantId, string uploadedBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("GDN");

            var entity = new DocumentNodeEntity
            {
                PublicId = publicId,
                CreatedBy = uploadedBy,
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
