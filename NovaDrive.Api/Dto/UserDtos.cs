#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class UserInputRequest
{
    public int? Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime LastLoginAt { get; set; }
    public PassengerProfileRequest? PassengerProfile { get; set; }
    public VehicleProfileRequest? VehicleProfile { get; set; }
}

public sealed class PassengerProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string HomeAddress { get; set; } = string.Empty;
    public int Points { get; set; }
    public string PreferredPaymentMethod { get; set; } = string.Empty;
}

public sealed class VehicleProfileRequest
{
    public string Vin { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public VehicleType VehicleType { get; set; }
    public int BuildYear { get; set; }
    public bool IsActive { get; set; }
}

public sealed class UserResponse
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public PassengerProfileResponse? PassengerProfile { get; set; }
    public VehicleProfileResponse? VehicleProfile { get; set; }
}

public sealed class PassengerProfileResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string HomeAddress { get; set; } = string.Empty;
    public int Points { get; set; }
    public string PreferredPaymentMethod { get; set; } = string.Empty;
}

public sealed class VehicleProfileResponse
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

public record AuthPassengerResponse(
    int Id,
    string FullName,
    string HomeAddress,
    int Points,
    string PreferredPaymentMethod,
    string Email);