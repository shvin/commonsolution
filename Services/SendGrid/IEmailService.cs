using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.SendGrid
{
    public interface IEmailService
    {
        Task SendTemplateEmailAsync(
        string toEmail,
        string templateKey,
        object dynamicData,
        string? toName = null);
    }
}
