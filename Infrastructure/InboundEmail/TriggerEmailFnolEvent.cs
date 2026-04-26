using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using CS.Domain.DBEntities;
using CS.Infrastructure.Database;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Domain.DBEntities.Integration;

namespace CS.Infrastructure.InboundEmail
{
    public class TriggerEmailFnolEvent
    {
        [return: ServiceBus(queueOrTopicName: "%email_fnol_logging_qname%", Connection = "ServiceBusConnection")]
        public static async Task<int> Run(
            [ServiceBusTrigger
                (queueName: "%email_fnol_qname%",
                Connection ="ServiceBusConnection")
            ] string fnolJson,
            ILogger logger)
        {
            logger.LogInformation($"Received email Json \n : {fnolJson}");

            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", true, true)
                .AddEnvironmentVariables()
                .Build();

            var connection = String.Empty;
            connection = config["CS_CIG_DbConnectionString"];
            
            var settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
            
            var services =
                new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();

            var db = services.GetService<CIGDbContext>();

            CIGDbService _cigDbService = new CIGDbService(db);

            dynamic message = JsonConvert.DeserializeObject(fnolJson);

            string _eTypeId = config["email.claim.new.ID"];
            string _pId = config["AzureLogicApp_GenericEmailListener_ID"];
/*
            Event e = await _cigDbService.LogEvent(
                    eventTypeId: Int32.Parse(_eTypeId),
                    publisherId: Int32.Parse(_pId),
                    refAttrName: "SendEmailId",
                    reAttrValue: string.Concat("",message.From, ""),
                    payload: JsonConvert.SerializeObject(message));

            logger.LogInformation($"Created event with ID : {e.ID}");
*/
            return 1;
        }
    }
}
