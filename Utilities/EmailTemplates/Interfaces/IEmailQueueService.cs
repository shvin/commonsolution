using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Utilities.EmailTemplates.Interfaces
{
    public interface IEmailQueueService
    {
        Task QueueEmailAsync(string templateName, string languageCode, object model, string toEmail);
    }
}
