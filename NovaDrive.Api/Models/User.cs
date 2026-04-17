#nullable enable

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

	public string Email { get; set; } = string.Empty;

	// Store only a secure password hash, never a plain-text password.
	public string PasswordHash { get; set; } = string.Empty;

	public UserRole Role { get; set; } = UserRole.Passenger;

	public DateTime LastLoginAt { get; set; }

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public Passenger? PassengerProfile { get; set; }
	public Vehicle? VehicleProfile { get; set; }
}
