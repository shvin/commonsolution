using CS.Base.Domain.SaaS;
using CS.Domain.Enums;

namespace CoPilotAdmin.Metadata
{
    public static class AdminMetadata
    {
        public static readonly AdminEntityMetadata TenantUsers =
            new AdminEntityMetadata
            {
                EntityName = "TenantUsers",
                IsTenantScoped = true,
                IconCss = "fas fa-users",
                DisplayProperty = "Email",
                Fields =
                {
                new() { Property = "PartitionKey", Label = "Tenant Id", ReadOnly = true },
                new() { Property = "PublicId", Label = "User Id", ReadOnly = true },
                new() { Property = "Email", Label = "Email", Required = true },
                new() { Property = "RowKey", Hidden = true }
                }
            };

        public static readonly AdminEntityMetadata TenantWallets =
            new AdminEntityMetadata
            {
                EntityName = "TenantWallets",
                IsTenantScoped = true,
                DisplayProperty = "Email",
                IconCss = "fas fa-wallet",
                Fields =
                {
                new() { Property = "PartitionKey", Label = "Tenant Id", ReadOnly = true },
                new() { Property = "PublicId", Label = "Wallet ID", ReadOnly = true },
                new() { Property = "RazorpayCustomerId", Label = "Razorpay Id" },
                new() { Property = "TotalAdded", Label = "Total Added" },
                new() { Property = "TotalSpent", Label = "Total Spent", Required = true },
                new() { Property = "CurrentBalance", Label = "Balance", Required = true }
                }
            };
        // Later:
        // public static readonly AdminEntityMetadata AllowedEmails = ...
        // public static readonly AdminEntityMetadata Features = ...
        
        public static readonly AdminEntityMetadata TenantUsersComposite = new()
        {
            EntityName = "Tenant Users (All Tenants)",
            Fields =
            {
                new() { Property = "Email", Label = "Email", ReadOnly = false },
                new() { Property = "TenantId", Label = "Tenant Id" },
                new()
                {
                    Property = "ProvisionedOn",
                    Label = "Provisioned On",
                    ReadOnly = true
                },
                new() { Property = "TenantActive", Label = "Tenant Active", InputType = "checkbox" }
            },

            RowActions =
            {
                new AdminRowAction
                {
                    Label = "Tenant Claims",
                    TargetController = "Claims",
                    TargetAction = "Index",
                    SourceField = "PublicId",
                    QueryParam = "TenantId"
                }
            }
        };
    }
}
