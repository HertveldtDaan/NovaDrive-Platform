#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class RideRequestInputRequest
{
    public int PassengerId { get; set; }
    public string PickupLocation { get; set; } = string.Empty;
    public string DestinationLocation { get; set; } = string.Empty;
}

public sealed class AssignVehicleInputRequest
{
    public int VehicleId { get; set; }
}

public sealed class RideStatusUpdateInputRequest
{
    public RideStatus Status { get; set; }
    public decimal? Amount { get; set; }
    public PaymentCurrency? Currency { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
    public string? BankTransactionReference { get; set; }
    public DateTime? PaidAt { get; set; }
}

public sealed class RideResponse
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public int VehicleId { get; set; }
    public string PickupLocation { get; set; } = string.Empty;
    public string DestinationLocation { get; set; } = string.Empty;
    public RideStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public PaymentResponse? Payment { get; set; }
}

public sealed class PaymentResponse
{
    public int Id { get; set; }
    public int RideId { get; set; }
    public decimal Amount { get; set; }
    public PaymentCurrency Currency { get; set; }
    public PaymentStatus Status { get; set; }
    public string BankTransactionReference { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
}
