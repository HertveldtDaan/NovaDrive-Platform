#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class RegisterPassengerRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string HomeAddress { get; set; } = string.Empty;
    public string PreferredPaymentMethod { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class AdminVehicleCreateRequest
{
    public string Vin { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public VehicleType VehicleType { get; set; }
    public int BuildYear { get; set; }
    public bool IsActive { get; set; }
}

public sealed class AdminVehicleCreateResponse
{
    public int Id { get; set; }
    public string Vin { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public VehicleType VehicleType { get; set; }
    public int BuildYear { get; set; }
    public bool IsActive { get; set; }
}
