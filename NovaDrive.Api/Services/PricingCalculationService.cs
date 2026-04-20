#nullable enable

namespace NovaDrive.Api.Services;

public interface IPricingCalculationService
{
    Task<PricingCalculationResult> CalculateRidePricingAsync(
        PricingCalculationRequest request,
        VehicleType vehicleType);
}

public sealed class PricingCalculationService(
    IOptions<PricingSettings> _pricingOptions,
    IDiscountCodeRepository _discountCodeRepository) : IPricingCalculationService
{
    private readonly PricingSettings _settings = _pricingOptions.Value;

    public async Task<PricingCalculationResult> CalculateRidePricingAsync(
        PricingCalculationRequest request,
        VehicleType vehicleType)
    {
        var result = new PricingCalculationResult();

        // === Phase 1: Base Calculation ===
        result.BaseFareEur = _settings.StartFareEur;

        result.DistanceKm = CalculateDistanceKm(
            request.PickupLatitude,
            request.PickupLongitude,
            request.DestinationLatitude,
            request.DestinationLongitude);
        result.DistanceFareEur = (decimal)result.DistanceKm * _settings.PricePerKmEur;

        result.DurationMinutes = CalculateDurationMinutes(request.StartedAt, request.CompletedAt);
        result.DurationFareEur = (decimal)result.DurationMinutes * _settings.PricePerMinuteEur;

        result.SubtotalBeforeMultipliersEur = result.BaseFareEur + result.DistanceFareEur + result.DurationFareEur;

        // === Phase 2: Vehicle Type Multiplier ===
        result.VehicleTypeMultiplier = GetVehicleTypeMultiplier(vehicleType);
        result.SubtotalAfterVehicleMultiplierEur = result.SubtotalBeforeMultipliersEur * result.VehicleTypeMultiplier;

        // === Phase 3: Night Surcharge ===
        result.IsNightTariff = IsNightTariff(request.RequestedAt);
        if (result.IsNightTariff)
        {
            result.NightSurchargeEur = result.SubtotalAfterVehicleMultiplierEur * (_settings.NightSurchargePercentage / 100m);
        }
        result.SubtotalAfterNightSurchargeEur = result.SubtotalAfterVehicleMultiplierEur + result.NightSurchargeEur;

        // === Phase 4: Loyalty Discount ===
        var loyaltyDiscountCap = result.SubtotalAfterNightSurchargeEur * 0.20m;
        var loyaltyDiscountBeforeCap = Math.Floor(request.PassengerLoyaltyPoints / 100m);
        result.LoyaltyDiscountEur = Math.Min(loyaltyDiscountBeforeCap, loyaltyDiscountCap);
        result.LoyaltyPointsConsumed = (int)loyaltyDiscountBeforeCap * 100;
        var subtotalAfterLoyalty = result.SubtotalAfterNightSurchargeEur - result.LoyaltyDiscountEur;

        // === Phase 5: Discount Code Validation and Application ===
        result.DiscountCodeDiscountEur = 0m;
        if (!string.IsNullOrWhiteSpace(request.DiscountCode))
        {
            var dcValidation = await ValidateAndApplyDiscountCodeAsync(
                request.DiscountCode,
                subtotalAfterLoyalty,
                request.PassengerId,
                request.RideId);

            if (dcValidation.IsValid)
            {
                result.AppliedDiscountCode = request.DiscountCode;
                result.DiscountCodeDiscountEur = dcValidation.DiscountValueEur;
            }
            else
            {
                throw new ValidationException("Invalid discount code.", new[]
                {
                    new FluentValidation.Results.ValidationFailure(nameof(request.DiscountCode), dcValidation.ErrorMessage ?? "Discount code is invalid.")
                });
            }
        }
        result.SubtotalAfterDiscountsEur = subtotalAfterLoyalty - result.DiscountCodeDiscountEur;

        // === Phase 6: Prevent Negatives ===
        result.SubtotalAfterDiscountsEur = Math.Max(0m, result.SubtotalAfterDiscountsEur);

        // === Phase 7: Calculate VAT ===
        var vatPercentage = _settings.VatPercentage / 100m;
        result.VatAmountEur = result.SubtotalAfterDiscountsEur * vatPercentage;
        result.SubtotalBeforeVatEur = result.SubtotalAfterDiscountsEur;
        result.FinalAmountEur = result.SubtotalAfterDiscountsEur + result.VatAmountEur;

        // === Phase 8: Enforce Minimum Fare (on VAT-inclusive result) ===
        if (result.FinalAmountEur < _settings.MinimumFareEur)
        {
            result.MinimumFareAdjustmentEur = _settings.MinimumFareEur - result.FinalAmountEur;
            result.FinalAmountEur = _settings.MinimumFareEur;
        }

        // === Phase 9: Round to 2 decimals ===
        result.FinalAmountEur = Math.Round(result.FinalAmountEur, 2);

        // === Phase 10: Currency Conversion (only at end, if requested) ===
        result.FinalCurrency = request.RequestedCurrency;
        result.ExchangeRateUsed = _settings.EurToUsdRate;

        if (request.RequestedCurrency == PaymentCurrency.USD)
        {
            result.FinalAmount = Math.Round(result.FinalAmountEur * _settings.EurToUsdRate, 2);
        }
        else
        {
            result.FinalAmount = result.FinalAmountEur;
        }

        // === Guard: Non-negative final amount ===
        result.FinalAmount = Math.Max(0m, result.FinalAmount);

        return result;
    }

    private double CalculateDistanceKm(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        const double earthRadiusKm = 6371d;

        var latitudeDelta = DegreesToRadians(latitude2 - latitude1);
        var longitudeDelta = DegreesToRadians(longitude2 - longitude1);

        var a = Math.Sin(latitudeDelta / 2) * Math.Sin(latitudeDelta / 2)
            + Math.Cos(DegreesToRadians(latitude1))
            * Math.Cos(DegreesToRadians(latitude2))
            * Math.Sin(longitudeDelta / 2)
            * Math.Sin(longitudeDelta / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusKm * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180d;

    private double CalculateDurationMinutes(DateTime? startedAt, DateTime? completedAt)
    {
        if (startedAt == null || completedAt == null)
        {
            return 0d;
        }

        return (completedAt.Value - startedAt.Value).TotalMinutes;
    }

    private decimal GetVehicleTypeMultiplier(VehicleType vehicleType)
    {
        return vehicleType switch
        {
            VehicleType.Standard => _settings.VehicleTypeMultipliers.Standard,
            VehicleType.Van => _settings.VehicleTypeMultipliers.Van,
            VehicleType.Luxury => _settings.VehicleTypeMultipliers.Luxury,
            _ => _settings.VehicleTypeMultipliers.Standard
        };
    }

    private bool IsNightTariff(DateTime requestedAt)
    {
        try
        {
            // Convert UTC to Brussels time (Europe/Brussels timezone)
            TimeZoneInfo brusselsTz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");
            var brusselsTime = TimeZoneInfo.ConvertTime(requestedAt, TimeZoneInfo.Utc, brusselsTz);
            var hour = brusselsTime.Hour;

            // Night tariff from 22:00 to 06:00
            return hour >= _settings.NightTimeWindow.StartHour || hour < _settings.NightTimeWindow.EndHour;
        }
        catch
        {
            // If timezone conversion fails, assume not night tariff
            return false;
        }
    }

    private async Task<DiscountCodeValidationResult> ValidateAndApplyDiscountCodeAsync(
        string code,
        decimal currentPriceEur,
        int passengerId,
        int rideId)
    {
        // Get discount code from repository
        var discountCode = await _discountCodeRepository.GetByCodeAsync(code);

        if (discountCode == null)
        {
            return new DiscountCodeValidationResult
            {
                IsValid = false,
                ErrorMessage = "Discount code not found or inactive."
            };
        }

        // Check expiry date
        if (discountCode.ExpiryDate < DateTime.UtcNow)
        {
            return new DiscountCodeValidationResult
            {
                IsValid = false,
                ErrorMessage = "Discount code has expired."
            };
        }

        // Check minimum ride value
        if (currentPriceEur < discountCode.MinimumRideValue)
        {
            return new DiscountCodeValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Ride value must be at least {discountCode.MinimumRideValue:C} to use this code."
            };
        }

        // Check one-time-per-passenger usage limit
        var existingUsage = await _discountCodeRepository.GetUsageByPassengerAndCodeAsync(passengerId, discountCode.Id);
        if (existingUsage != null)
        {
            return new DiscountCodeValidationResult
            {
                IsValid = false,
                ErrorMessage = "You have already used this discount code."
            };
        }

        // Calculate discount value
        decimal discountValue = discountCode.Type == DiscountType.Percentage
            ? currentPriceEur * (discountCode.Value / 100m)
            : discountCode.Value;

        // Ensure discount doesn't exceed current price
        discountValue = Math.Min(discountValue, currentPriceEur);

        return new DiscountCodeValidationResult
        {
            IsValid = true,
            DiscountValueEur = discountValue
        };
    }
}
