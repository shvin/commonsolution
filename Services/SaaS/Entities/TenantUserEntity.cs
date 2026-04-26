using CS.Base.Entities.Common;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Base.Utilities;
using CS.Domain.Enums;
using CS.Infrastructure.AzureTableStorage.Entities;

//using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Entities
{
    public class TenantUserEntity: BaseTableEntity, IAdminEntity
    {
        [IgnoreDataMember] // Previously this was persisted
        public string TenantId => PartitionKey; // Parent Link
        
        [IgnoreDataMember]
        public string UserId => RowKey;         // Unique Identity
        
        public string PublicId { get; set; } // Continue for backward compatibility. Remove later.

        // Data Properties
        public string Email { get; set; }
        public string? FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; } = string.Empty;
        public Boolean IsProfileComplete { get; set; } = false;
        public UserType Type { get; set; } = UserType.Member;

        // External IDs (IDP links)
        public string? AzureAdUserId { get; set; }
        public string? IDMSUserId { get; set; }
        
        public static TenantUserEntity CreateNew(string tenantPartitionKey)
        {
            var publicId = PublicIdGenerator.GenerateWithTimestamp("TUE");

            var entity = new TenantUserEntity
            {
                PublicId = publicId,
                CreatedBy = "System",
                CreatedOn = DateTime.UtcNow
            };

            entity.SetGeneratedKeysWithPublicId(partitionKey: tenantPartitionKey, publicId: publicId);

            return entity;
        }
        public static TenantUserEntity CreateNew(string tenantId, string email)
        {
            var entity = new TenantUserEntity 
            {
                Email = email.ToLower().Trim(), // Always normalize
            };

            // PK = The Parent Tenant ID
            // RK = A stable, unique ID (TUE-Hex-Random)
            entity.SetChildKeys(tenantId, "TUE");

            return entity;
        }

        public string GetDisplayName() => Email;
        public string GetPartitionKey() => PartitionKey;
        public string GetRowKey() => RowKey;
        public string GetPublicId() => PublicId;
    }
}
