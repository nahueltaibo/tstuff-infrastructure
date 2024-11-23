using System.Net.Mail;
using Microsoft.Extensions.Options;
using TStuff.Notifications.Configuration;

namespace TStuff.Notifications.Email.Providers.Smtp
{
    public class SmtpClientAdapter : ISmtpClient
    {
        private readonly SmtpOptions _options;

        public SmtpClientAdapter(IOptions<SmtpOptions> options)
        {
            _options = options.Value;
        }

        public async Task<SmtpResponse> SendAsync(SmtpMessage message, CancellationToken cancellationToken = default)
        {
            try
            {
                using var smtpClient = new SmtpClient(_options.Host, _options.Port)
                {
                    EnableSsl = _options.EnableSsl,
                    Credentials = new System.Net.NetworkCredential(_options.Username, _options.Password)
                };

                using var mailMessage = ConvertToMailMessage(message);
                await smtpClient.SendMailAsync(mailMessage);

                return new SmtpResponse { IsSuccess = true };
            }
            catch (Exception ex)
            {
                return new SmtpResponse 
                { 
                    IsSuccess = false, 
                    ErrorMessage = ex.Message 
                };
            }
        }

        private MailMessage ConvertToMailMessage(SmtpMessage message)
        {
            var mailMessage = new MailMessage
            {
                From = new MailAddress(message.From.Email, message.From.Name),
                Subject = message.Subject,
                Body = message.Body,
                IsBodyHtml = message.IsBodyHtml
            };

            foreach (var to in message.To)
            {
                mailMessage.To.Add(new MailAddress(to.Email, to.Name));
            }

            foreach (var cc in message.Cc)
            {
                mailMessage.CC.Add(new MailAddress(cc.Email, cc.Name));
            }

            foreach (var bcc in message.Bcc)
            {
                mailMessage.Bcc.Add(new MailAddress(bcc.Email, bcc.Name));
            }

            return mailMessage;
        }
    }
} 