namespace OAuthAndIdentity.Options
{
    public class SmtpOptions
    {
        public string Secrets { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Port { get; set; }
        public string Host { get; set; } = string.Empty;
    }
}
