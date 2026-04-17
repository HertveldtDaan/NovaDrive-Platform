#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class MaintenanceInputRequest
{
    public int VehicleId { get; set; }
    public DateTime ServiceDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public int NextServiceMileage { get; set; }
}

public sealed class MaintenanceResponse
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public DateTime ServiceDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string TechnicianName { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public int NextServiceMileage { get; set; }
    public VehicleSummaryResponse? Vehicle { get; set; }
}

public sealed class VehicleSummaryResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Vin { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public VehicleType VehicleType { get; set; }
    public int BuildYear { get; set; }
    public bool IsActive { get; set; }
}
