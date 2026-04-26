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
    public class LogFnolEmail
    {
        public static async Task Run(
            [ServiceBusTrigger
                (queueName: "%email_fnol_processing_qname%",
                Connection ="ServiceBusConnection")
            ] int eventId,
            ILogger logger)
        {
            logger.LogInformation($"Received event : {eventId}");

            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", true, true)
                .AddEnvironmentVariables()
                .Build();

            var connection = String.Empty;
            connection = config["CS_CIG_DbConnectionString"];

            var services =
                new ServiceCollection()
                    .AddDbContext<CIGDbContext>(x => x.UseSqlServer(connection))
                    .BuildServiceProvider();

            var _cigDBContext = services.GetService<CIGDbContext>();

            CIGDbService _cigDbService = new CIGDbService(_cigDBContext);

            email_attachment ema = _cigDbService.GetAttachmentsOfEmail(eventId: eventId);

            logger.LogInformation($"STORAGELOCATION : {ema.storageLocation}");
            logger.LogInformation($"ATTACHMENTFILENAME : {ema.fileName}");
        }
    }
}
