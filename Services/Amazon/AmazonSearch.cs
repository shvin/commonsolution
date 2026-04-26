using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Net.Http;
using CS.Infrastructure.AzureStorage;
using Microsoft.Extensions.DependencyInjection;
using CS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Azure;
using System.Net;
using System.Collections;
using Microsoft.Azure.Documents.ChangeFeedProcessor.Logging;
using Microsoft.Extensions.Options;
using CS.Common.Options;
using CS.Domain.DBEntities.Integration;
using Newtonsoft.Json;
using System.Collections.Generic;
using Microsoft.Identity.Client;
using cag.common.models.AmazonBusiness;
using Microsoft.AspNetCore.Mvc;
using CS.Domain.DBEntities.ClaimsAssistant;
using CS.Domain.DTO.Integration;
using System.Text;
using CS.Domain.DBEntities.ClaimsManager;
using CS.Infrastructure.Http;
using CS.Domain.Utilities.JsonUtils;
using CS.Domain.Enums;

namespace CS.Services.Amazon
{
    public class AmazonFunctions
    {
        private static AzureSettings _azureSettings;
        private static SendGridSettings _sendGridSettings;
        private static CIGDbService _cigDbService;
        private static Event e;
        public static async Task ProcessNewAmazonRequests(
            [TimerTrigger("0 */1 * * * *", RunOnStartup = true)] TimerInfo timerInfo,
            ExecutionContext executionContext,
            ILogger logger)
        {
            
            Console.WriteLine($"Amazon Job started at IST : {TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"))}!");

            string logSource =
                string.Concat(
                    System.Reflection.Assembly.GetExecutingAssembly().EntryPoint.DeclaringType.Namespace
                    , ":"
                    , executionContext.FunctionName);

            string logId = executionContext.InvocationId.ToString();

            DateTime centuryBegin = new DateTime(2001, 1, 1);
            DateTime currentDate = DateTime.Now;

            long elapsedTicks = currentDate.Ticks - centuryBegin.Ticks;

            var randomPublicId = new RandomPublicId();
            string rKey = string.Concat(elapsedTicks.ToString(), ":", Guid.NewGuid().ToString());

            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", true, true)
                .AddEnvironmentVariables()
                .Build();

            _azureSettings = config.GetSection("Azure").Get<AzureSettings>();
            _sendGridSettings = config.GetSection("SendGrid").Get<SendGridSettings>();

            CSInfraCommon csInfraCommon = new CSInfraCommon(_azureSettings, logSource, logId);

            PublisherDTO publisherDTO = null;

            SystemTextJsonUseCase systemTextJsonUseCase = new SystemTextJsonUseCase();

            var connection = _azureSettings.SQLDatabase.ConnectionString;

            var sp = new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();

            var _cigDBContext = sp.GetService<CIGDbContext>();
            _cigDbService = new CIGDbService(_cigDBContext);

            string callbackUri = string.Empty;
            SubscriberDTO subscriberDTO = null;

            var amazonSearchRequests =
                (
                    from et in _cigDBContext.EventType
                    join e in _cigDBContext.Event on et.ID equals e.EventTypeID
                    where et.Code == config["AmazonSearchEventTypeCode"]
                    where e.IsProcessed == false
                    select new
                    {
                        e.ID,
                        e.PublicId,
                        e.Payload,
                        e.PublisherID
                    }
                ).ToList();

            await csInfraCommon.LogServiceProgressAsync("", $"Total requests to process {amazonSearchRequests.Count}");

            foreach (var e in amazonSearchRequests)
            {
                string eventPublicId = e.PublicId;

                try
                {
                    await csInfraCommon.LogServiceProgressAsync(e.PublicId, $"Started Processing");
                    await csInfraCommon.LogServiceProgressAsync(
                        rKey, eventPublicId,
                        Enum.GetNames<InventoryTranscriptionWorkflowStep>().Length,
                        0);

                    string publisherCode = _cigDbService.GetEventPublisher(eventPublicId);

                    List<AssessmentContentResult> iList = JsonConvert.DeserializeObject<List<AssessmentContentResult>>(e.Payload);

                    string abUrlBase = "https://na.business-api.amazon.com";
                    string abUrlPath = "/products/2020-08-26/products?locale=en_US&productRegion=US&facets=OFFERS,IMAGES&fulfillmentType=AMAZON_FULFILLMENT&availability=2661600011&keywords={keywords}&primeEligible=1";

                    string _ABAuthURL = "https://api.amazon.com/auth/O2/token";
                    string _ABClientID = "amzn1.application-oa2-client.9a15019de02b438499ade6c93e07b3bf";
                    string _ABClientSecret = "amzn1.oa2-cs.v1.e1c41c75311d82f83de03dd1ecef3846dc9216b211facf39779e1a6298ead2ea";
                    string _ABRefreshToken = "Atzr|IwEBIFBxs2MeEsYS7yus_u7mJHTGz8JDCL7ctRLqRA2x_45FrNXxWrWd8aOVXJGEwAsUf_uZZHL2UQjR2YXETMe1zyf9OJYUvz0gTKCYaJK62OQTpUBeF38nc4gbJECmWvNaxthemeDcE38Y4fFHr-w7y7ujBcygBqSr0QNhhDlV2NKoG9BWC65pzPiWeVr-tr0lv5BnntUtxwhUWNsy8-JZ4vjO0XULYuapxKiduQQl_Mq7lSr-l1l8otmbnD3fE-fgTYMLXVG3ag_pP-FERnmOP12ii5iJS9jv2JhIhLx80-WNTEXWHBRj9dH9OXLByN5phv4kUxGhPzmD-zxXb2U9zyUB1QS0Vf_YVxesGKbEiRBsHL6f3DoC9hCfU_cGISBew5L_AKrfNRpM0zUPNS0igCa1MPyo7onl19TZ9k2M1rV4DA";
                    string _ABGrantType = "refresh_token";

                    var abAccessToken = await GetAccessToken(_ABAuthURL, _ABClientID, _ABClientSecret, _ABRefreshToken, _ABGrantType);

                    var response = new HttpResponseMessage();

                    List<PricingContentItem> pciList = new List<PricingContentItem>();

                    foreach (AssessmentContentResult assessmentItem in iList)
                    {
                        string abSearchUrl = abUrlBase + abUrlPath;

                        HttpClient _httpClient = new HttpClient();
                        abSearchUrl = abSearchUrl.Replace("{keywords}", assessmentItem.Name);

                        Console.WriteLine($"Searching @ Amazon for : {assessmentItem.ID} : {assessmentItem.Name}");
                        Console.WriteLine($"Calling URL : {abSearchUrl}");

                        var request = new HttpRequestMessage(HttpMethod.Get, abSearchUrl);
                        request.Headers.Add("x-amz-access-token", abAccessToken);
                        request.Headers.Add("x-amz-user-email", "claims_ab@genpact.com");
                        request.Headers.Add("X-Amz-Date", "20240402T103735Z");

                        try
                        {
                            response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                            response.EnsureSuccessStatusCode();

                            string responseContentStream = await response.Content.ReadAsStringAsync();
                            //Console.WriteLine($"Recieved response from Amazon : {responseContentStream}");

                            var settings = new JsonSerializerSettings
                            {
                                NullValueHandling = NullValueHandling.Ignore,
                                MissingMemberHandling = MissingMemberHandling.Ignore
                            };

                            dynamic abContent = JsonConvert.DeserializeObject<dynamic>(responseContentStream);
                            IEnumerable<CatalogSearchResult> abResults =
                                JsonConvert.DeserializeObject<IEnumerable<CatalogSearchResult>>(abContent.products.ToString());
                            
                            Console.WriteLine($"Amazon search returned {abResults.Count()} results");
                            
                            Console.WriteLine($"Creating AssessmentContentItem");

                            AssessmentContentItem aci = new AssessmentContentItem();
                            aci.EventID = e.ID;
                            aci.AssessmentLineID = assessmentItem.ID;
                            aci.Description = assessmentItem.Name;
                            aci.Model = assessmentItem.Model;
                            string q = assessmentItem.Quantity;
                            if (!string.IsNullOrEmpty(q))
                                aci.NumberOfItems = Int32.Parse(assessmentItem.Quantity);
                            aci.PricingContentItems = new List<PricingContentItem>();

                            _cigDBContext.AssessmentContentItem.Add(aci);

                            if (abResults != null || abResults.Any())
                            {
                                Console.WriteLine($"Creating PricingContentItem");

                                foreach (CatalogSearchResult item in abResults)
                                {
                                    var pci = new PricingContentItem();

                                    pci.Url = item.url;
                                    pci.Description = item.title;

                                    if (item.includedDataTypes.OFFERS.Count > 0)
                                    {
                                        pci.Price = (decimal?)item.includedDataTypes.OFFERS[0].price.value.amount;
                                        pci.Currency = item.includedDataTypes.OFFERS[0].price.value.currencyCode;
                                        pci.Condition = item.includedDataTypes.OFFERS[0].productCondition;
                                        pci.VendorName = item.includedDataTypes.OFFERS[0].merchant.name;
                                    }

                                    pci.Asin = item.asin;
                                    pci.Source = item.includedDataTypes.IMAGES[0].small.url;
                                    pci.ManufacturerName = item.productOverview.Manufacturer;

                                    aci.PricingContentItems.Add(pci);
                                }
                            }
                            else
                            {
                                Console.WriteLine($"Amazon search returned 0 results");
                            }
                        }
                        catch (HttpRequestException httpException)
                        {
                            Console.WriteLine($"Error when invoked Amazon API \n");
                            Console.WriteLine($"httpException.Message : {httpException.Message} \n");
                            Console.WriteLine($"httpException.StatusCode : {httpException.StatusCode} \n");

                            var builder = new StringBuilder(Environment.NewLine);
                            foreach (var header in response.Headers)
                            {
                                builder.AppendLine($"{header.Key}: {header.Value}");
                            }

                            Console.WriteLine($"response.Headers : \n {builder.ToString()}");
                        }
                        var pricingResponseSaveResult = await _cigDBContext.SaveChangesAsync();

                        await Task.Delay(1000);
                    }
                    EventLog el =
                        await _cigDbService.LogEventProcessing(
                            eventId: e.ID,
                            isSuccessful: true,
                            error: "",
                            outboundPayload: "");
                }
                catch (Exception ex)
                {

                }
            }
        }
        static private async Task<string> GetAccessToken(
            string ABAuthURL, string ABClientID, string ABClientSecret, 
            string ABRefreshToken, string ABGrantType)
        {
            var formContent = new FormUrlEncodedContent(new[]
                                        {
                                        new KeyValuePair<string, string>("client_id", ABClientID),
                                        new KeyValuePair<string, string>("client_secret", ABClientSecret),
                                        new KeyValuePair<string, string>("refresh_token", ABRefreshToken),
                                        new KeyValuePair<string, string>("grant_type", ABGrantType)
                                        });


            HttpClient _httpTokenClient = new HttpClient();

            var tokenResponse = await _httpTokenClient.PostAsync(ABAuthURL, formContent);
            if (tokenResponse.IsSuccessStatusCode == false)
            {

                throw new Exception(string.Format("Failed to get token"));

            }
            var tokenResponseString = tokenResponse.Content.ReadAsStringAsync().Result;
            var tokenResponseObject = JsonConvert.DeserializeObject<dynamic>(tokenResponseString);
            string token = tokenResponseObject.access_token;

            return token;
        }
    }
}
