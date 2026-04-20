#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class RideRequestInputRequest
{
    public int PassengerId { get; set; }
    public double? PickupLocationLatitude { get; set; }
    public double? PickupLocationLongitude { get; set; }
    public double? DestinationLocationLatitude { get; set; }
    public double? DestinationLocationLongitude { get; set; }
}

public sealed class AssignVehicleInputRequest
{
    public int VehicleId { get; set; }
}

public sealed class RideStatusUpdateInputRequest
{
    public RideStatus Status { get; set; }
    public PaymentCurrency? Currency { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
    public string? BankTransactionReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? DiscountCode { get; set; }
}

public sealed class RideResponse
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public int VehicleId { get; set; }
    public double PickupLocationLatitude { get; set; }
    public double PickupLocationLongitude { get; set; }
    public double DestinationLocationLatitude { get; set; }
    public double DestinationLocationLongitude { get; set; }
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
    public string? AppliedDiscountCode { get; set; }
}
