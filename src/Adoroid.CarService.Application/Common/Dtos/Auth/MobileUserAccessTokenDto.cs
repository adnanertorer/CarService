namespace Adoroid.CarService.Application.Common.Dtos.Auth;

public class MobileUserAccessTokenDto
{
    public string Token { get; set; }
    public DateTime Expiration { get; set; }
    public string RefreshToken { get; set; }
    public DateTime RefreshTokenExpiration { get; set; }
    public string FullName { get; set; }
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}
