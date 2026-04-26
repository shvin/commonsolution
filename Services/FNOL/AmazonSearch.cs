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
using OpenAI;
using Azure.AI.OpenAI;
using System.Net;
using System.Collections;
using OpenAI.Audio;
using Microsoft.Azure.Documents.ChangeFeedProcessor.Logging;
using Microsoft.Extensions.Options;
using CS.Common.Options;
//using CS.CIG.Infrastructure.AzureOpenAI;
//using Microsoft.SemanticKernel.Connectors.OpenAI;
using OpenAI.Chat;
using CS.Domain.DBEntities.Integration;
using Newtonsoft.Json;
using System.Collections.Generic;
using Microsoft.Identity.Client;
using Microsoft.Azure.Amqp.Framing;
using Azure.Messaging.ServiceBus;
using cag.common.models.AmazonBusiness;
using Microsoft.AspNetCore.Mvc;
using CS.Domain.DBEntities.ClaimsAssistant;
using CS.Domain.DTO.Integration;
using System.Text;
using CS.Domain.DBEntities.ClaimsManager;

namespace CS.Infrastructure.InventoryTranscription
{
    public class AmazonSearch
    {
        public static async Task Run(
            [ServiceBusTrigger
                    (queueName: "%inv_amazonsearch_qname%",
                    Connection = "CS_CIG_ServiceBusConnection")
            ]string eventPublicId,
            ILogger logger)
        {
            try
            {
                logger.LogInformation($"Received event : {eventPublicId}");

                var config = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", true, true)
                    .AddEnvironmentVariables()
                    .Build();

                var connection = String.Empty;
                connection = config["CS_CIG_DbConnectionString"];

                var sp = new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .AddDbContext<CSDbContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();

                var _cigDBContext = sp.GetService<CIGDbContext>();
                var _csDBContext = sp.GetService<CSDbContext>();

                CIGDbService _cigDbService = new CIGDbService(_cigDBContext);

                Event e = await _cigDBContext.Event.Where(e => e.PublicId == eventPublicId).FirstAsync();
/*
                switch (publisherCode)
                {
                    case "cs.webapp.vendor":
                        break;

                    case "genpact.claimsmanager.opsportal":
                        break;
                }
*/
                //logger.LogInformation($"e.Payload : \n {e.Payload}");
                //dynamic jo = JObject.Parse(e.Payload);
                List<AssessmentContentResult> iList = JsonConvert.DeserializeObject<List<AssessmentContentResult>>(e.Payload);

                string abUrlBase = "https://na.business-api.amazon.com";
                string abUrlPath = "/products/2020-08-26/products?locale=en_US&productRegion=US&facets=OFFERS,IMAGES&fulfillmentType=AMAZON_FULFILLMENT&availability=2661600011&keywords={keywords}&primeEligible=1";
                
                string _ABAuthURL = "https://api.amazon.com/auth/O2/token";
                    //config["CS_CIG_AzureOAI_Whisper_Key"];
                string _ABClientID = "amzn1.application-oa2-client.283a7feef6bb4e31812070cbaa3281ba";
                    //config["CS_CIG_AzureOAI_Whisper_Key"];
                string _ABClientSecret = "amzn1.oa2-cs.v1.d25d79654ded6ff8848d6ed0678db44a1f8edc9578631ec6b0d4b5101ec39372";
                    //config["CS_CIG_AzureOAI_Whisper_Key"];
                string _ABRefreshToken = "Atzr|IwEBIB8cpAwgHKSyRbiKsGGfxOOMYrJchktTo4EDVct4vAULQ0JBLrOfo2zw4MCgP2hPV_Dcm-fV_gXERRImrQ1pkcVSye8N1nn-ujpKs3hUDrBICnGYS9Yhwjk4ahk6sH2H9UxMDi-mHsJ9hfAuFRE2sNBe5AkoMoNtg6tA092PsgsYAuSqPs6yn2sea9uOrBaOpfYljmaDRlzmEob1z8F6fhs89_WtmwmxpJMPz2bpYluzxRTveRiIvDvAJ4WcamYuYsYSYtMnxHjDU5ssCGN0a7S4e-vjAuDTxvTzrAWlMyid_o90SDCOtlBELejOK6_Ul6YaCVx7v48NLnRojdaePXm8";
                    //config["CS_CIG_AzureOAI_Whisper_Key"];
                string _ABGrantType = "refresh_token";
                    //config["CS_CIG_AzureOAI_Whisper_Key"];

                var abAccessToken = await GetAccessToken(_ABAuthURL, _ABClientID, _ABClientSecret, _ABRefreshToken, _ABGrantType);

                var response = new HttpResponseMessage();

                List<PricingContentItem> pciList = new List<PricingContentItem>();

                foreach (AssessmentContentResult assessmentItem in iList)
                {
                    string abSearchUrl = abUrlBase + abUrlPath;

                    HttpClient _httpClient = new HttpClient();
                    abSearchUrl = abSearchUrl.Replace("{keywords}", assessmentItem.Name);

                    Console.WriteLine($"Searching @ Amazon for : {assessmentItem.Name}");
                    Console.WriteLine($"Calling URL : {abSearchUrl}");

                    var request = new HttpRequestMessage(HttpMethod.Get, abSearchUrl);
                    request.Headers.Add("x-amz-access-token", abAccessToken);
                    request.Headers.Add("x-amz-user-email", "claims_ab@genpact.com");
                    request.Headers.Add("X-Amz-Date", "20240402T103735Z");

                    Console.WriteLine($"Searching Amazon for item : {assessmentItem.ID}");

                    try
                    {
                        response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                        response.EnsureSuccessStatusCode();

                        string responseContentStream = await response.Content.ReadAsStringAsync();
                        Console.WriteLine($"Recieved response from Amazon : {responseContentStream}");

                        var settings = new JsonSerializerSettings
                        {
                            NullValueHandling = NullValueHandling.Ignore,
                            MissingMemberHandling = MissingMemberHandling.Ignore
                        };

                        dynamic abContent = JsonConvert.DeserializeObject<dynamic>(responseContentStream);
                        IEnumerable<CatalogSearchResult> abResults = 
                            JsonConvert.DeserializeObject<IEnumerable<CatalogSearchResult>>(abContent.products.ToString());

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

                        _csDBContext.AssessmentContentItem.Add(aci);

                        if (abResults != null || abResults.Any())
                        {
                            Console.WriteLine($"Amazon search returned {abResults.Count()} results. Creating PricingContentItem");

                            foreach (CatalogSearchResult item in abResults)
                            {
                                //logger.LogInformation($"Processing Response for item : {item.title}");                        

                                var pci = new PricingContentItem();

                                //pci.AssessmentContentItemID = assessmentItem.ID;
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
                                //pciList.Add(pci);

                                /*_csDBContext.PricingContentItem.Add(pci);
                                var pricingResponseSaveResult = await _csDBContext.SaveChangesAsync();*/
                            }
                        }
                        else
                        {
                            Console.WriteLine($"Amazon search returned 0 results");
                        }
                    }
                    catch(HttpRequestException httpException)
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
                    var pricingResponseSaveResult = await _csDBContext.SaveChangesAsync();

                    await Task.Delay(1000);
                }

                //var pricingResponseSaveResult = await _csDBContext.SaveChangesAsync();

                /*foreach (PricingContentItem r in pciList)
                {
                    _csDBContext.PricingContentItem.Add(r);
                }*/
                //var pricingResponseSaveResult = await _csDBContext.SaveChangesAsync();

                e.IsProcessed = true;
                e.IsSuccessful = true;

                //CIGDbService _cigDbService = new CIGDbService(_cigDBContext);

                EventLog el = await _cigDbService.LogEventProcessing(
                    eventId: e.ID,
                    isSuccessful: true,
                    error: "",
                    outboundPayload: "");
            }
            catch (Exception e)
            {
                logger.LogInformation($"Error while processing event {eventPublicId} : {e.Message + " === " + e.StackTrace.ToString() +  e.InnerException.ToString()}");
            }
        }

        static private async Task<string> GetAccessToken(string ABAuthURL, string ABClientID, string ABClientSecret, string ABRefreshToken, string ABGrantType)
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
