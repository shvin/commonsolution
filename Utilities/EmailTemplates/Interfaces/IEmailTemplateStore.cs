using CS.Utilities.EmailTemplates.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Utilities.EmailTemplates.Interfaces
{
    public interface IEmailTemplateStore
    {
        Task<EmailTemplate?> GetAsync(string name, string lang);
        Task SaveAsync(EmailTemplate template);
        Task<IEnumerable<EmailTemplate>> ListAsync();
        Task<string?> GetTemplateContentAsync(string templateName, string culture);
    }
}
