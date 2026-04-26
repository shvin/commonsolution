using CS.Base.Enums;
using CS.Base.Interfaces.SaaS;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using CS.Services.SaaS.Entities.Template;
using CS.Services.SaaS.Interfaces;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SaaS.Services
{
    public class SaaSPlanService: ISaaSPlanService
    {
        private readonly IEntityService<TemplatePlanEntity> _templatePlanEntityService;
        private readonly IEntityService<TemplatePlanFeatureEntity> _templatePlanFeatureEntityService;
        private readonly IEntityService<TemplatePlanFeatureLimitEntity> _templatePlanFeatureLimitEntityService;

        private readonly ILogger<SaaSPlanService> _logger;
        public SaaSPlanService(
            IEntityService<TemplatePlanEntity> templatePlanEntityService
            , IEntityService<TemplatePlanFeatureEntity> templatePlanFeatureEntityService
            , IEntityService<TemplatePlanFeatureLimitEntity> templatePlanFeatureLimitEntityService
            , ILogger<SaaSPlanService> logger)
        {
            _templatePlanEntityService = templatePlanEntityService;
            _templatePlanFeatureEntityService = templatePlanFeatureEntityService;
            _templatePlanFeatureLimitEntityService = templatePlanFeatureLimitEntityService;

            _logger = logger;
        }

        string freePlanJson = @"
{
  ""plans"": [
    {
      ""code"": ""Free"",
      ""description"": ""Free usage, with limits. Single user tenant."",
      ""features"": [
        {
          ""code"": ""LegalAssist"",
          ""description"": ""AIAssist for Case data"",
          ""limits"": [
            {
              ""type"": ""FileCount"",
              ""value"": 3,
              ""timeScope"": ""PerDay""
            }
          ]
        }
      ]
    },
    {
      ""code"": ""Standard"",
      ""description"": ""Paid usage, with no limits. Single user tenant."",
      ""features"": [
        {
          ""code"": ""LegalAssist"",
          ""description"": ""AIAssist for Case data"",
          ""limits"": [
            {
              ""type"": ""FileCount"",
              ""value"": 0,
              ""timeScope"": ""PerDay""
            }
          ]
        }
      ]
    },
    {
      ""code"": ""Team"",
      ""description"": ""Paid usage, with no limits. Multi user tenant."",
      ""features"": [
        {
          ""code"": ""LegalAssist"",
          ""description"": ""AIAssist for Case data"",
          ""limits"": [
            {
                ""type"": ""FileCount"",
                ""value"": 0,
                ""timeScope"": ""PerDay""
            }
          ]
        }
      ]
    }
  ]
}
";
        public async Task SeedTemplatePlans(CancellationToken cancellationToken = default)
        {
            var root = JObject.Parse(freePlanJson);
            var plansArray = root["plans"] as JArray;

            foreach (var plan in plansArray!)
            {
                string planCode = plan["code"]!.ToString();
                string planPartitionKey = "TemplatePlan";
                string planRowKey = planCode;

                // Check if Plan exists
                TemplatePlanEntity tPlan = 
                    await _templatePlanEntityService.GetAsync(planPartitionKey, planRowKey);

                if (tPlan is null)
                {
                    var planEntity = new TemplatePlanEntity
                    {
                        PartitionKey = planPartitionKey,
                        RowKey = planRowKey,
                        Code = Enum.Parse<PlanType>(planCode),
                        Description = plan["description"]!.ToString()
                    };
                    await _templatePlanEntityService.UpsertAsync(planEntity);
                    Console.WriteLine($"✅ Inserted Plan: {planCode}");
                }
                else
                {
                    Console.WriteLine($"ℹ️ Plan '{planCode}' already exists. Skipping.");
                }

                var featureArray = plan["features"] as JArray;
                if (featureArray != null)
                {
                    foreach (var feature in featureArray)
                    {
                        string featureCode = feature["code"]!.ToString();
                        string featurePartitionKey = string.Concat("-", planPartitionKey, planRowKey);
                        string featureRowKey = featureCode;

                        TemplatePlanFeatureEntity tpFeature =
                            await _templatePlanFeatureEntityService.GetAsync(featurePartitionKey, featureRowKey);

                        if (tpFeature is null)
                        {
                            var featureEntity = new TemplatePlanFeatureEntity
                            {
                                PartitionKey = $"{planPartitionKey}-{planRowKey}",
                                RowKey = featureRowKey,
                                Code = featureCode,
                                Description = feature["description"]!.ToString()
                            };
                            await _templatePlanFeatureEntityService.UpsertAsync(featureEntity);
                            Console.WriteLine($"✅ Inserted Feature: {featureCode}");
                        }
                        else
                        {
                            Console.WriteLine($"ℹ️ Feature '{featureCode}' already exists. Skipping.");
                        }

                        var limitsArray = feature["limits"] as JArray;
                        if (limitsArray != null)
                        {
                            foreach (var limit in limitsArray)
                            {
                                // Composite key: FeatureId + LimitType + TimeScope (for uniqueness)
                                string limitType = limit["type"]!.ToString();
                                string timeScope = limit["timeScope"]!.ToString();
                                string limitPartitionKey = $"{planPartitionKey}-{planRowKey}-{featureCode}";
                                string limitRowKey = $"{limitType}-{timeScope}";

                                TemplatePlanFeatureLimitEntity tpfLimit =
                                    await _templatePlanFeatureLimitEntityService.GetAsync(limitPartitionKey, limitRowKey);
                                if (tpfLimit is null)
                                {
                                    var limitEntity = new TemplatePlanFeatureLimitEntity
                                    {
                                        PartitionKey = limitPartitionKey,
                                        RowKey = limitRowKey,
                                        LimitType = Enum.Parse<LimitType>(limit["type"]!.ToString()),
                                        Value = (int)limit["value"]!,
                                        TimeScope = Enum.Parse<TimeScope>(limit["timeScope"]!.ToString())
                                    };
                                    await _templatePlanFeatureLimitEntityService.UpsertAsync(limitEntity);
                                    Console.WriteLine($"✅ Inserted Limit: {limitRowKey}");
                                }
                                else
                                {
                                    Console.WriteLine($"ℹ️ Limit '{limitRowKey}' already exists. Skipping.");
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}