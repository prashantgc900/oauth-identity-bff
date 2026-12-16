namespace OAuthIdentity.Tests.Fakes
{
    public class FakeEmailContract
    {
        public IReadOnlyList<string> Recipients { get; set; } = null!;
        public string Subject { get; set; } = null!;
        public string Body { get; set; } = null!;
    }
}
