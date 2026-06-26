namespace TruOS.Auth.Server.Data;
public class UserEntity
{
    public string Id { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string Salt { get; set; } = default!;
    public string? UserName { get; set; }
    public string? CompanyName { get; set; }
    public string? BusinessType { get; set; }
    public string? Street { get; set; }
    public string? City { get; set; }
    public string? Postcode { get; set; }
    public string? Country { get; set; }
    public string? Phone { get; set; }
    public string? WebUrl { get; set; }
    public string? AvatarPath { get; set; }
    public DateTime CreatedUtc { get; set; }
}
