using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using OAuthAndIdentity.Options;
using MailKit;

namespace OAuthAndIdentity.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(IReadOnlyList<string> recipients, string subject, string body, CancellationToken token);
    }

    public class EmailService(IOptions<SmtpOptions> options, ILogger<EmailService> logger) : IEmailService
    {
        private readonly SmtpOptions smtpOptions = options.Value;
        public async Task SendEmailAsync(IReadOnlyList<string> recipients, string subject, string body, CancellationToken token)
        {
            var emailMessage = new MimeMessage();
            emailMessage.From.Add(new MailboxAddress("OAuth And Identity", smtpOptions.Email));

            foreach (var recipient in recipients)
            {
                emailMessage.To.Add(MailboxAddress.Parse(recipient));
            }

            emailMessage.Subject = subject;
            emailMessage.Body = new TextPart("plain")
            {
                Text = body
            };

            using (var client = new SmtpClient())
            {
                try
                {
                    await client.ConnectAsync(smtpOptions.Host, smtpOptions.Port, SecureSocketOptions.StartTls, token);
                    await client.AuthenticateAsync(smtpOptions.Email, smtpOptions.Secrets, token);
                    await client.SendAsync(emailMessage, token);

                    logger.LogInformation("Email sent to {UsersCount} users", recipients.Count);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to send email");
                    throw;
                }
                finally
                {
                    if (client.IsConnected)
                    {
                        await client.DisconnectAsync(true, CancellationToken.None);
                    }
                }
            }
        }
    }
}
