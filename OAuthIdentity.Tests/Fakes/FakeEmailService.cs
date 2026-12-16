using OAuthAndIdentity.Services;

namespace OAuthIdentity.Tests.Fakes
{
    public class FakeEmailService : IEmailService
    {
        public List<FakeEmailContract> Sent { get; } = [];
        public Task SendEmailAsync(IReadOnlyList<string> recipients, string subject, string body, CancellationToken token)
        {
            Sent.Add((new FakeEmailContract
            {
                Recipients = recipients,
                Body = body,
                Subject = subject,
            }));

            return Task.CompletedTask;
        }
    }
}
