using CoPilotAdmin.Metadata;
using CS.Base.Domain.SaaS;
using CS.Base.Interfaces.AzureTableStorage;
using CS.Billing.Entities;
using CS.Infrastructure.AzureTableStorage.Entities;
using CS.Services.SaaS.Entities;

namespace CoPilotAdmin.Helpers
{
    public static class AdminEntityRegistry
    {
        private static readonly Dictionary<string, AdminEntityDefinition> _entities
            = new();

        static AdminEntityRegistry()
        {
            Register<TenantUserEntity>("tenant-users", AdminMetadata.TenantUsers);
            Register<TenantWalletEntity>("tenant-wallet", AdminMetadata.TenantWallets);
            //Register<AllowedEmailEntity>("allowed-emails", AdminMetadata.AllowedEmails);
            // Register more here
        }

        public static void Register<T>(
            string key,
            AdminEntityMetadata meta)
            where T : BaseTableEntity, IAdminEntity, new()
        {
            _entities[key] = new AdminEntityDefinition
            {
                Key = key,
                EntityType = typeof(T),
                Metadata = meta
            };
        }

        public static AdminEntityDefinition Get(string key)
            => _entities.TryGetValue(key, out var def)
                ? def
                : throw new Exception($"Unknown admin entity: {key}");

        public static IEnumerable<AdminEntityDefinition> All()
            => _entities.Values;
    }
    public class AdminEntityDefinition
    {
        public string Key { get; set; } = default!;
        public Type EntityType { get; set; } = default!;
        public AdminEntityMetadata Metadata { get; set; } = default!;
    }
}
