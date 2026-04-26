using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CS.Infrastructure.SendGrid.Models;

namespace CS.Infrastructure.SendGrid
{
    public interface ISendGridService
    {
        Task SendAsync(EmailMessage message, string subject, string htmlBody, string? textBody);
    }
}
