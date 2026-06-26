namespace TruOS.Auth.Server.Data;
public class RefreshTokenEntity
{
    public string Id { get; set; } = default!;
    public string UserId { get; set; } = default!;
    public string TokenHash { get; set; } = default!;   // SHA-256 of the refresh token
    public DateTime ExpiresUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }
}
