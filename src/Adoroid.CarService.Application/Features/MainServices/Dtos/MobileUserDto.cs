namespace Adoroid.CarService.Application.Features.MainServices.Dtos;

public class MobileUserDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; }
    public string Surname { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
}
