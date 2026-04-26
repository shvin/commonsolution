using CS.Base.Enums;
using CS.Base.Interfaces;
using CS.Base.Utilities;
using CS.Common;
using CS.Infrastructure.AzureTableStorage.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Entities
{
    public class DocumentChatEntity : BaseTableEntity
    {
        public string PublicId { get; set; } = default!;
        public string? Title { get; set; }        
        public static DocumentChatEntity CreateNew(string saaSTenantId, string createdBy)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("DOC");

            var entity = new DocumentChatEntity
            {
                PublicId = publicId,
                CreatedBy = createdBy,
                Title = $"New Document Chat"
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: saaSTenantId, publicId: publicId);

            return entity;
        }
    }
}
