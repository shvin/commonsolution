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
    public class ProcessFnolEmail
    {
        [return: ServiceBus(queueOrTopicName: "%email_fnol_processing_qname%", Connection = "ServiceBusConnection")]
        public static async Task<int> Run(
            [ServiceBusTrigger
                (queueName: "%email_fnol_logging_qname%",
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

            Event e = await _cigDBContext.Event.Where(e => e.ID == eventId).FirstAsync();

            var settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };

            dynamic message = JsonConvert.DeserializeObject(e.Payload);

            EmailMessage em = new EmailMessage();

            em.EventId = eventId;
            em.FROM = message.From;
            em.INTERNETMESSAGEID = message.InternetMessageId;
            em.MESSAGEID = message.MessageId;
            em.CONVERSATIONID = message.ConversationId;
            em.HASATTACHMENT = message.HasAttachments;
            em.STORAGELOCATION = message.AttachmentsLocation;

            em.SUBJECT = message.Subject;
            em.TO = message.To;

            string iMsgId = message.InternetMessageId;
            //em.PublicId = message.AttachmentsLocation;//iMsgId.Substring(1, 38);

            //await db.EmailMessage.AddAsync(em);
            //await db.SaveChangesAsync();

            if (message.Attachments.Count > 0)
            {
                foreach (dynamic ema in message.Attachments)
                {
                    EmailMessageAttachment _ema = new EmailMessageAttachment();
                    _ema.ATTACHMENTORIGINALNAME = ema;
                    //_ema.ATTACHMENTLOCATION = message.AttachmentsLocation;
                    _ema.Message = em;
                    await _cigDBContext.EmailMessageAttachment.AddAsync(_ema);
                }
            }
            else
            {
                await _cigDBContext.EmailMessage.AddAsync(em);
            }

            await _cigDBContext.SaveChangesAsync();
            
            return eventId;
        }
    }
}
