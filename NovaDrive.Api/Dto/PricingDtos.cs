#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class PricingCalculationRequest
{
    public int RideId { get; set; }
    public int PassengerId { get; set; }
    public int VehicleId { get; set; }
    public double PickupLatitude { get; set; }
    public double PickupLongitude { get; set; }
    public double DestinationLatitude { get; set; }
    public double DestinationLongitude { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int PassengerLoyaltyPoints { get; set; }
    public string? DiscountCode { get; set; }
    public PaymentCurrency RequestedCurrency { get; set; }
}

public sealed class PricingCalculationResult
{
    public decimal BaseFareEur { get; set; }
    public decimal DistanceFareEur { get; set; }
    public double DistanceKm { get; set; }
    public decimal DurationFareEur { get; set; }
    public double DurationMinutes { get; set; }
    public decimal SubtotalBeforeMultipliersEur { get; set; }
    public decimal VehicleTypeMultiplier { get; set; }
    public decimal SubtotalAfterVehicleMultiplierEur { get; set; }
    public bool IsNightTariff { get; set; }
    public decimal NightSurchargeEur { get; set; }
    public decimal SubtotalAfterNightSurchargeEur { get; set; }
    public int LoyaltyPointsConsumed { get; set; }
    public decimal LoyaltyDiscountEur { get; set; }
    public string? AppliedDiscountCode { get; set; }
    public decimal DiscountCodeDiscountEur { get; set; }
    public decimal SubtotalAfterDiscountsEur { get; set; }
    public decimal MinimumFareAdjustmentEur { get; set; }
    public decimal SubtotalBeforeVatEur { get; set; }
    public decimal VatAmountEur { get; set; }
    public decimal FinalAmountEur { get; set; }
    public decimal ExchangeRateUsed { get; set; }
    public decimal FinalAmount { get; set; }
    public PaymentCurrency FinalCurrency { get; set; }
}

public sealed class DiscountCodeValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public decimal DiscountValueEur { get; set; }
}
