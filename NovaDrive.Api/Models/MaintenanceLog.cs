namespace NovaDrive.Api.Models;

public class MaintenanceLog
{
    public int Id { get; set; }

    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } 

    public DateTime ServiceDate { get; set; }
    public string Description { get; set; }
    public string TechnicianName { get; set; }
    public decimal Cost { get; set; }
    public int NextServiceMileage { get; set; }
}