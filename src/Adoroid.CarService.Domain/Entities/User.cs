using Adoroid.CarService.Domain.Enums;
using Poseidon.Core.Abstracts.Entites.Tenancy;

namespace Adoroid.CarService.Domain.Entities;

public class User : TenantEntity<Guid, Guid>
{
    public User()
    {
        UserToCompanies = new HashSet<UserToCompany>();
    }
    public string Name { get; set; }
    public string Surname { get; set; }
    public string Password { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string? RefreshToken { get; set; }
    public string? OtpCodeHash { get; set; }
    public OtpPurpose? OtpPurpose { get; set; }
    public DateTime? OtpExpiresAt { get; set; }
    public int OtpAttemptCount { get; set; }
    public DateTime? RefreshTokenExpr { get; set; }
    public bool? IsActive { get; set; }
    public bool EmailConfirmed { get; set; }

    public ICollection<UserToCompany>? UserToCompanies { get; set; } 
}
