namespace TruOS.Auth.Server.Contracts;
public record SignInRequest(string Email, string Password);
public record RegisterRequest(string Email, string Password);
public record ProfileDto(string? UserName,string? CompanyName,string? BusinessType,string? Street,string? City,string? Postcode,string? Country,string? Phone,string? WebUrl,string? AvatarPath);
public record CompleteRequest(string Email, string Password, ProfileDto Profile);
public record ChangePasswordRequest(string NewPassword);
public record RefreshRequest(string RefreshToken);
public record TokenResponse(string AccessToken, string RefreshToken, string UserId, string Email);
public record ErrorResponse(string Code, string Message);
