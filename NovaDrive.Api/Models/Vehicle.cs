#nullable enable

namespace NovaDrive.Api.Models;

public enum VehicleType
{
    Standard,
    Van,
    Luxury
}

public class Vehicle
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string Vin { get; set; }
    public string LicensePlate { get; set; }
    public string Model { get; set; }
    public VehicleType VehicleType { get; set; }
    public int BuildYear { get; set; }
    public bool IsActive { get; set; }

    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
    public ICollection<Maintenance> Maintenances { get; set; } = new List<Maintenance>();
}