namespace OAuthAndIdentity.Options
{
    public class RateLimitOptions
    {
        public int PermitLimit { get; set; }
        public int WindowSeconds { get; set; }
    }
}
