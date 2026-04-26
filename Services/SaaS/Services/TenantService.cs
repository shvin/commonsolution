/*using CS.Infra.SQLServer;*/
using CS.Base.Entities.SaaS;
/*using CS.Infra.SQLServer.Extensions;*/
using CS.Services.SaaS.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Base.Common;
using CS.Domain.Dto.SaaS;
using Microsoft.EntityFrameworkCore;
using CS.Base.Enums;
using CS.Common;
using System.Numerics;
using System.Threading;
/*using Microsoft.Data.SqlClient;*/
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities;
using CS.Services.SaaS.Entities.Template;
using System.Security.Cryptography;
using CS.Base.Domain;
using CS.Base.Domain.Billing.Interfaces;
using CS.Base.Domain.SaaS;
using CS.Base.Interfaces.SaaS;
using TenantDTO = CS.Base.Domain.SaaS.TenantDTO;
using CS.Base.Domain.UserIdentity;
using DocumentFormat.OpenXml.Office2010.Excel;

namespace CS.Services.SaaS.Services
{
    public class TenantService : ITenantService
    {
        private readonly ILogger<TenantService> _logger;
        /*private readonly IBusinessUnitProvider _businessUnitProvider;*/
        private readonly IEntityService<TenantUserEntity> _tUserService;
        private readonly IEntityService<TenantEntity> _tenantService;
        //private readonly ITenantPaymentService _paymentService;
        private readonly ITokenCreditService _tokenCreditService;

        /*private readonly IEntityService<TemplatePlanEntity> _templatePlanEntityService;
        private readonly IEntityService<TemplatePlanFeatureEntity> _templatePlanFeatureEntityService;
        private readonly IEntityService<TemplatePlanFeatureLimitEntity> _templatePlanFeatureLimitEntityService;*/

        /*private readonly IEntityService<TenantPlanEntity> _tenantPlanEntityService;
        private readonly IEntityService<TenantPlanFeatureEntity> _tenantPlanFeatureEntityService;
        private readonly IEntityService<TenantPlanFeatureLimitEntity> _tenantPlanFeatureLimitEntityService;*/

        private readonly IEntityService<UserLookupEntity> _userLookupService;

        public TenantService(IEntityService<UserLookupEntity> userLookupService, ITokenCreditService tokenCreditService/*, IEntityService<TemplatePlanFeatureLimitEntity> templatePlanFeatureLimitEntityService, IEntityService<TemplatePlanFeatureEntity> templatePlanFeatureEntityService, IEntityService<TemplatePlanEntity> templatePlanEntityService, IEntityService<TenantPlanFeatureLimitEntity> tenantPlanFeatureLimitEntityService, IEntityService<TenantPlanFeatureEntity> tenantPlanFeatureEntityService, IEntityService<TenantPlanEntity> tenantPlanEntityService*/, IEntityService<TenantEntity> tenantService, IEntityService<TenantUserEntity> tUserService, ILogger<TenantService> logger/*, IBusinessUnitProvider businessUnitProvider*//*, ITenantPaymentService paymentService*/)
        {
            _tokenCreditService = tokenCreditService;
            /*_templatePlanEntityService = templatePlanEntityService;
            _templatePlanFeatureEntityService = templatePlanFeatureEntityService;
            _templatePlanFeatureLimitEntityService = templatePlanFeatureLimitEntityService;*/
            /*_tenantPlanFeatureLimitEntityService = tenantPlanFeatureLimitEntityService;
            _tenantPlanFeatureEntityService = tenantPlanFeatureEntityService;
            _tenantPlanEntityService = tenantPlanEntityService;*/
            _tenantService = tenantService;
            _tUserService = tUserService;
            _logger = logger;
            /*_businessUnitProvider = businessUnitProvider;*/
            _userLookupService = userLookupService;
            //_paymentService = paymentService;
        }
        public async Task<TableServiceResult<TenantCreationResult>> CreateFreeTenantAsync(string tid, string sub, TenantDTO tenantDto, CancellationToken cancellationToken = default)
        {
            // 1️⃣ Business Unit code (for future partitioning / tagging)
            // Get BU from appsettings (via IBusinessUnitProvider)
            //var appsettingsBUCode = _businessUnitProvider.GetCurrentBusinessUnit(); // e.g., "LEGAL"

            // 2️⃣ Check if user already exists in this IdP tenant
            var tUsers = await _tUserService.QueryAsync(tid, tu => tu.AzureAdUserId == sub);
            var tExistingUser = tUsers.FirstOrDefault();

            if (tExistingUser is not null)
            {
                _logger.LogInformation("Tenant user already exists for AzureAdUserId {Sub}", sub);

                return TableServiceResult<TenantCreationResult>.Ok(
                    new TenantCreationResult(tExistingUser.PartitionKey, tExistingUser.PublicId),
                    message: $"Tenant user exists with Email Id {tenantDto.AdminUser.Email}.",
                    statusCode: "AlreadyExists");
            }

            // 3️⃣ Create Tenant entity
            var newTenant = TenantEntity.CreateNew(tenantDto.Description, idpTenantId: tid, TenantType.Free);
            var tenantResult = await _tenantService.UpsertAsync(newTenant);
            var tenantEntity = tenantResult.Entity;

            // 4️⃣ Create Tenant User entity (Admin)
            var newTUser = TenantUserEntity.CreateNew(tenantEntity.PartitionKey);
            newTUser.Email = tenantDto.AdminUser.Email;
            newTUser.AzureAdUserId = sub;
            newTUser.IDMSUserId = sub;
            newTUser.Type = Domain.Enums.UserType.Admin; // User created during tenant setup is Admin by default.

            var tenantUserResult = await _tUserService.UpsertAsync(newTUser);
            var tenantUserEntity = tenantUserResult.Entity;

            // Commented because now everyhting around credits
            //await CloneTemplatePlanInlineAsync(tNew.Entity.PartitionKey, "Free", PlanType.Free);

            // 5 Add free credits
            await _tokenCreditService.CreditTokensAsync(tenantEntity.PartitionKey, 1000, "FREE_INIT", "System");
            //await _paymentService.AddFreeCreditsAsync(tenantEntity.PartitionKey, "LegalGENIE", 1000);

            // 6 Return success
            return TableServiceResult<TenantCreationResult>.Ok(
                new TenantCreationResult(
                    TenantId: tenantEntity.PartitionKey,
                    UserId: tenantUserEntity.PublicId),
                    message: "Tenant onboarded with 100K free credits.");

            
        }
        public async Task<TableServiceResult<TenantCreationResult>> CreateFreeTenantAsync(NormalizedIdentity identity, CancellationToken cancellationToken = default)
        {
            // STEP 1: FAST PATH: Check the "Bridge" (UserLookup)
            // If this exists, we are 100% finished.
            var lookup = await _userLookupService.GetByKeysAsync(identity.ExternalUserId, identity.Provider);
            if (lookup != null)
                return TableServiceResult<TenantCreationResult>.Ok(
                    new TenantCreationResult(
                        TenantId: lookup.InternalTenantId, UserId: lookup.InternalUserId)
                    ,message: "Tenant already onboarded.");


            // STEP 2: SLOW PATH / REPAIR: Check if a User record ALREADY exists (The "Ghost User") (Cleanup for previous partial failure)
            // We search across partitions for the External ID (Use your QueryAcrossTenants method)
            // If we are here, it means the bridge is missing, but the User/Tenant might exist.
            var partialUser = await _tUserService.QuerySingleAcrossTenantsAsync(u => u.AzureAdUserId == identity.ExternalUserId);

            string internalTenantId;
            string internalUserId;

            if (partialUser != null)
            {
                // We found a "Ghost User" from a previous failed attempt. 
                _logger.LogWarning("Repairing partial onboarding for {Email}. Found User but no Lookup.", partialUser.Email);
                // Reuse their IDs instead of creating duplicates.
                internalTenantId = partialUser.TenantId;
                internalUserId = partialUser.UserId;

                // We have to comment this so that downstream we can "Repair" the user setup
                /*return TableServiceResult<TenantCreationResult>.Ok(
                    new TenantCreationResult(partialUser.TenantId, partialUser.UserId),
                    message: $"User with Email {partialUser.Email} exists in Tenant {partialUser.TenantId}.",
                    statusCode: "AlreadyExists");*/
            }
            else
            {
                // NEW ONBOARDING: Create everything from scratch
                // We use UpsertAsync everywhere to ensure we don't crash if a record exists

                // STEP 3: Create Tenant (If not already created)
                var newTenant = TenantEntity.CreateNew($"{identity.Email}'s Organization", identity.TenantId, TenantType.Free);
                var tenantResult = await _tenantService.UpsertAsync(newTenant);
                
                internalTenantId = newTenant.TenantId; // RowKey

                // STEP 4: Create User
                var newTUser = TenantUserEntity.CreateNew(internalTenantId, identity.Email);
                newTUser.AzureAdUserId = identity.ExternalUserId;
                newTUser.IDMSUserId = identity.ExternalUserId;
                newTUser.Type = Domain.Enums.UserType.Admin; // User created during tenant setup is Admin by default.
                await _tUserService.UpsertAsync(newTUser);

                internalUserId = newTUser.UserId; // RowKey
            }

            // STEP 5: THE REPAIR STEP: (Re)Create the Bridge (Crucial!)
            // Because we didn't 'return' above, we ALWAYS try to create the lookup record here.
            var lookupEntry = UserLookupEntity.Create(identity.ExternalUserId, "EntraCIAM", internalTenantId, internalUserId, identity.Email);
            await _userLookupService.UpsertAsync(lookupEntry);

            // STEP 6: Credits (Idempotent: The credit service should check if 'FREE_INIT' was already given)
            await _tokenCreditService.CreditTokensAsync(internalTenantId, 1000, "FREE_INIT", "System");

            return TableServiceResult<TenantCreationResult>.Ok(
                new TenantCreationResult(
                    TenantId: internalTenantId,
                    UserId: internalUserId),
                    message: "Tenant onboarded with 100K free credits.");

            /* ===== ORIGINAL Code ===== */

            // 1️⃣ Business Unit code (for future partitioning / tagging)
            // Get BU from appsettings (via IBusinessUnitProvider)
            //var appsettingsBUCode = _businessUnitProvider.GetCurrentBusinessUnit(); // e.g., "LEGAL"

            // 2️⃣ Check if user already exists in this IdP tenant
            /*var tUsers = await _tUserService.QueryAsync(tid, tu => tu.AzureAdUserId == sub);
            var tExistingUser = tUsers.FirstOrDefault();*/

            /*if (tExistingUser is not null)
            {
                _logger.LogInformation("Tenant user already exists for AzureAdUserId {Sub}", sub);

                return TableServiceResult<TenantCreationResult>.Ok(
                    new TenantCreationResult(tExistingUser.PartitionKey, tExistingUser.PublicId),
                    message: $"Tenant user exists with Email Id {tenantDto.AdminUser.Email}.",
                    statusCode: "AlreadyExists");
            }*/

            // 3️⃣ Create Tenant entity
            /*var newTenant = TenantEntity.CreateNew(tenantDto.Description, idpTenantId: tid, TenantType.Free);
            var tenantResult = await _tenantService.UpsertAsync(newTenant);
            var tenantEntity = tenantResult.Entity;*/

            // 4️⃣ Create Tenant User entity (Admin)
            /*var newTUser = TenantUserEntity.CreateNew(tenantEntity.PartitionKey);
            newTUser.Email = tenantDto.AdminUser.Email;
            newTUser.AzureAdUserId = sub;
            newTUser.IDMSUserId = sub;
            newTUser.Type = Domain.Enums.UserType.Admin; // User created during tenant setup is Admin by default.*/

            /*var tenantUserResult = await _tUserService.UpsertAsync(newTUser);
            var tenantUserEntity = tenantUserResult.Entity;*/

            // Commented because now everyhting around credits
            //await CloneTemplatePlanInlineAsync(tNew.Entity.PartitionKey, "Free", PlanType.Free);

            // 5 Add free credits
            /*await _tokenCreditService.CreditTokensAsync(tenantEntity.PartitionKey, 1000, "FREE_INIT", "System");*/
            //await _paymentService.AddFreeCreditsAsync(tenantEntity.PartitionKey, "LegalGENIE", 1000);

            // 6 Return success
            /*return TableServiceResult<TenantCreationResult>.Ok(
                new TenantCreationResult(
                    TenantId: tenantEntity.PartitionKey,
                    UserId: tenantUserEntity.PublicId),
                    message: "Tenant onboarded with 100K free credits.");*/
        }
        /*private async Task CloneTemplatePlanInlineAsync(string tenantId, string planId, PlanType planType)
        {
            // tenant = "", planId = "Free", planType = PlanType.Free
            var tpPlans = await _templatePlanEntityService.QueryAsync(tp => tp.PartitionKey == "TemplatePlans" && tp.RowKey == planId && tp.Code == planType);
            var tpPlan = tpPlans.FirstOrDefault();

            var newTenantPlan = TenantPlanEntity.CreateNew(tenantId, tpPlan.Description, PlanType.Free);
            var tNewTenantPlan = await _tenantPlanEntityService.UpsertAsync(newTenantPlan);

            var tpPlanFeatures = await _templatePlanFeatureEntityService.QueryAsync(tpf => tpf.TemplatePlanId == tpPlan.PartitionKey);

            foreach (var tpPlanFeature in tpPlanFeatures)
            {
                var newTPlanFeature = 
                    TenantPlanFeatureEntity.CreateNew(
                        tenantId, tpPlanFeature.Code, tpPlanFeature.Description, tNewTenantPlan.Entity.RowKey);
                var tNewTPlanFeature = await _tenantPlanEntityService.UpsertAsync(newTenantPlan);

                //var tpPlanFeatureLimits = await _templatePlanFeatureLimitEntityService.QueryAsync(tpfl => tpfl.TemplatePlanId == tpPlan.PartitionKey);
            }
        }*/
    }
}
