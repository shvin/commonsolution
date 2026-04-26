using CS.Common.Options;
using CS.Domain.Exceptions;
using CS.Domain.Integration.AdobeSign;
using CS.Domain.Integration.SendGrid;
using SendGrid;
using SendGrid.Helpers.Mail;
using SendGrid.Helpers.Mail.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infrastructure.OutComm
{
    public class CSSendGridClient
    {
        private static SendGridClient _sgClient;
        public CSSendGridClient(string apiKey)
        {
            _sgClient = new SendGridClient(apiKey);
        }
        
        public async Task<CSSendGridResponse> SendSimpleEmail(CSSendGridRequest sgRequest)
        {
            CSSendGridResponse csSGResponse = new CSSendGridResponse();
            SendGridMessage sgMessage = new SendGridMessage();

            try
            {
                sgMessage.SetSubject(sgRequest.EmailSubject);

                sgMessage.AddContent(MimeType.Text, sgRequest.PlainTextBody);
                sgMessage.AddContent(MimeType.Html, sgRequest.HtmlBody);

                var fromEmailAddress =
                    new EmailAddress(
                        email: sgRequest.FromEmail.EmailId,
                        name: sgRequest.FromEmail.DisplayName);

                sgMessage.SetFrom(fromEmailAddress);

                List<EmailAddress> toList = new List<EmailAddress>();
                if (sgRequest.ToEmails.Count >= 1)
                {
                    foreach (var toEmail in sgRequest.ToEmails)
                    {
                        EmailAddress email = new EmailAddress();
                        email.Email = toEmail.EmailId;
                        email.Name = toEmail.DisplayName;
                        toList.Add(email);
                    }
                    sgMessage.AddTos(toList);
                }

                List<EmailAddress> ccList = new List<EmailAddress>();
                if (sgRequest.CcEmails.Count >= 1)
                {
                    foreach (var ccEmail in sgRequest.ToEmails)
                    {
                        EmailAddress email = new EmailAddress();
                        email.Email = ccEmail.EmailId;
                        email.Name = ccEmail.DisplayName;
                        ccList.Add(email);
                    }
                    sgMessage.AddCcs(ccList);
                }

                List<EmailAddress> bccList = new List<EmailAddress>();
                if (sgRequest.BccEmails.Count >= 1)
                {
                    foreach (var bccEmail in sgRequest.ToEmails)
                    {
                        EmailAddress email = new EmailAddress();
                        email.Email = bccEmail.EmailId;
                        email.Name = bccEmail.DisplayName;
                        bccList.Add(email);
                    }
                    sgMessage.AddBccs(bccList);
                }
                
                SendGrid.Response sgResponse = await _sgClient.SendEmailAsync(sgMessage);
                
                csSGResponse.Body = await sgResponse.Body.ReadAsStringAsync();

                if (sgResponse.StatusCode == System.Net.HttpStatusCode.Accepted)
                {                    
                    string sgMessageId = 
                        sgResponse.Headers.GetValues(name: "X-Message-Id").First();
                    csSGResponse.MessageId = sgMessageId;
                    csSGResponse.ResponseHeaders = sgResponse.Headers.ToString();
                }
                else
                {
                    csSGResponse.IsSuccessfull = false;
                    csSGResponse.ErrorDescription = 
                        String.Join("SendGrid error: ", sgResponse.StatusCode.ToString());
                }

            }
            catch (Exception ex)
            {
                throw new CSSendGridException(ex.Message, ex)
                {
                    EmailId = $"{ string.Join(" ==> ", sgRequest.ToEmails)}",
                    ErrorDescription = $"Unknown exception while sending email"
                };
            }

            return csSGResponse;
        }
    }
}
