namespace OAuthAndIdentity.Dtos.Response
{
    public class UserClaimsResponse
    {
        public bool? IsAuthenticated { get; set; }
        public string? Name { get; set; } = string.Empty;
        public List<ClaimResponse> Claims { get; set; } = [];
    }
}
