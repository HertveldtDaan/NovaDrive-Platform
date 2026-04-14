namespace NovaDrive.Api.Models;

public enum UserRole
{
    Passenger,
    Admin,
    Vehicle
}

public class User
{
    public int Id { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public UserRole Role { get; set; } 
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Passenger PassengerProfile { get; set; }
    public Vehicle VehicleProfile { get; set; }
}
