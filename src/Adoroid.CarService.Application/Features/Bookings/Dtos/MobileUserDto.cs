namespace Adoroid.CarService.Application.Features.Bookings.Dtos;

public class MobileUserDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; }
    public string Surname { get; set; }
    public string Email { get; set; }
}
