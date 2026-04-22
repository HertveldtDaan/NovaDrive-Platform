#nullable enable

namespace NovaDrive.Api.Services;

public interface IRideService
{
    Task<ICollection<RideResponse>> GetAllRides();
    Task<RideResponse?> GetRideById(int id);
    Task<RideResponse> RequestRide(RideRequestInputRequest request);
    Task<RideResponse?> AssignVehicle(int rideId, AssignVehicleInputRequest request);
    Task<RideResponse?> UpdateRideStatus(int rideId, RideStatusUpdateInputRequest request, int? authorizedVehicleId = null);
    Task<RideResponse?> PayRideNow(int rideId, RidePayNowInputRequest request);
}

public sealed class RideService(
    IRideRepository _rideRepository,
    IPulseTelemetryRepository _pulseTelemetryRepository,
    IPaymentRepository _paymentRepository,
    IUserRepository _userRepository,
    IDiscountCodeRepository _discountCodeRepository,
    IPricingCalculationService _pricingService,
    IPdfReceiptService _pdfReceiptService,
    IHostEnvironment _hostEnvironment,
    ILogger<RideService> _logger,
    IMapper _mapper,
    IValidator<RideRequestInputRequest> _rideRequestValidator,
    IValidator<AssignVehicleInputRequest> _assignVehicleValidator,
    IValidator<RideStatusUpdateInputRequest> _rideStatusValidator,
    IValidator<RidePayNowInputRequest> _ridePayNowValidator) : IRideService
{
    public async Task<ICollection<RideResponse>> GetAllRides()
    {
        var rides = await _rideRepository.GetAllRides();
        return _mapper.Map<ICollection<RideResponse>>(rides);
    }

    public async Task<RideResponse?> GetRideById(int id)
    {
        var ride = await _rideRepository.GetRideById(id);
        if (ride == null)
        {
            return null;
        }

        return _mapper.Map<RideResponse>(ride);
    }

    public async Task<RideResponse> RequestRide(RideRequestInputRequest request)
    {
        var validationResult = await _rideRequestValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException("Invalid ride request data.", validationResult.Errors);
        }

        var passenger = await _rideRepository.GetPassengerById(request.PassengerId);
        if (passenger == null)
        {
            throw new KeyNotFoundException($"Passenger with id {request.PassengerId} was not found.");
        }

        var vehicle = await GetClosestVehicleAsync(request);
        if (vehicle == null)
        {
            throw new KeyNotFoundException($"No active vehicle of type {request.VehicleType} with recent telemetry is available at the moment.");
        }

        var ride = new Ride
        {
            PassengerId = passenger.Id,
            VehicleId = vehicle.Id,
            PickupLocationLatitude = request.PickupLocationLatitude!.Value,
            PickupLocationLongitude = request.PickupLocationLongitude!.Value,
            DestinationLocationLatitude = request.DestinationLocationLatitude!.Value,
            DestinationLocationLongitude = request.DestinationLocationLongitude!.Value,
            Status = RideStatus.Requested,
            RequestedAt = DateTime.UtcNow.AddHours(2)
        };

        await _rideRepository.AddRide(ride);
        await _rideRepository.SetVehicleActiveState(vehicle.Id, false);

        var createdRide = await _rideRepository.GetRideById(ride.Id) ?? ride;
        return _mapper.Map<RideResponse>(createdRide);
    }

    public async Task<RideResponse?> AssignVehicle(int rideId, AssignVehicleInputRequest request)
    {
        var validationResult = await _assignVehicleValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException("Invalid vehicle assignment data.", validationResult.Errors);
        }

        var ride = await _rideRepository.GetRideById(rideId);
        if (ride == null)
        {
            return null;
        }

        if (ride.VehicleId == request.VehicleId)
        {
            return _mapper.Map<RideResponse>(ride);
        }

        var vehicle = await _rideRepository.GetVehicleById(request.VehicleId);
        if (vehicle == null)
        {
            throw new KeyNotFoundException($"Vehicle with id {request.VehicleId} was not found.");
        }

        if (!vehicle.IsActive)
        {
            throw new ValidationException("Vehicle assignment failed.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(request.VehicleId), "Assigned vehicle must be active.")
            });
        }

        var previousVehicleId = ride.VehicleId;
        ride.VehicleId = request.VehicleId;

        await _rideRepository.UpdateRide(ride);
        await _rideRepository.SetVehicleActiveState(request.VehicleId, false);

        if (previousVehicleId != request.VehicleId)
        {
            await _rideRepository.SetVehicleActiveState(previousVehicleId, true);
        }

        return _mapper.Map<RideResponse>(ride);
    }

    private async Task<Vehicle?> GetClosestVehicleAsync(RideRequestInputRequest request)
    {
        var activeVehicles = await _rideRepository.GetActiveVehicles();
        if (activeVehicles.Count == 0)
        {
            return null;
        }

        Vehicle? closestVehicle = null;
        double closestDistance = double.MaxValue;

        foreach (var vehicle in activeVehicles)
        {
            if (vehicle.VehicleType != request.VehicleType)
            {
                continue;
            }

            var telemetry = await _pulseTelemetryRepository.GetLatestByVehicleIdAsync(vehicle.Id.ToString());
            if (telemetry == null)
            {
                continue;
            }

            var distance = CalculateDistanceKm(
                request.PickupLocationLatitude!.Value,
                request.PickupLocationLongitude!.Value,
                telemetry.Latitude,
                telemetry.Longitude);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestVehicle = vehicle;
            }
        }

        return closestVehicle;
    }

    private static double CalculateDistanceKm(double latitude1, double longitude1, double latitude2, double longitude2)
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

    public async Task<RideResponse?> UpdateRideStatus(int rideId, RideStatusUpdateInputRequest request, int? authorizedVehicleId = null)
    {
        var validationResult = await _rideStatusValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException("Invalid ride status update data.", validationResult.Errors);
        }

        var ride = await _rideRepository.GetRideById(rideId);
        if (ride == null)
        {
            return null;
        }

        if (authorizedVehicleId.HasValue && ride.VehicleId != authorizedVehicleId.Value)
        {
            throw new ValidationException("Invalid vehicle authorization.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(authorizedVehicleId), "The provided vehicle API key is not allowed to update this ride.")
            });
        }

        if (ride.Status is RideStatus.Completed or RideStatus.Cancelled)
        {
            throw new ValidationException("Invalid ride status transition.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(request.Status), "Completed or cancelled rides cannot be updated.")
            });
        }

        if (ride.Status == RideStatus.Requested && request.Status == RideStatus.Completed)
        {
            throw new ValidationException("Invalid ride status transition.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(request.Status), "Ride must be InProgress before it can be Completed.")
            });
        }

        ride.Status = request.Status;

        if (request.Status == RideStatus.InProgress)
        {
            ride.StartedAt = DateTime.UtcNow.AddHours(2);
        }

        if (request.Status == RideStatus.Completed)
        {
            ride.CompletedAt = DateTime.UtcNow.AddHours(2);

            var rideVehicle = ride.Vehicle ?? await _rideRepository.GetVehicleById(ride.VehicleId);
            if (rideVehicle == null)
            {
                throw new ValidationException("Invalid ride state.", new[]
                {
                    new FluentValidation.Results.ValidationFailure(nameof(ride.VehicleId), "Vehicle for this ride could not be loaded.")
                });
            }

            await _rideRepository.SetVehicleActiveState(rideVehicle.Id, true);

            var existingPayment = await _paymentRepository.GetPaymentByRideId(ride.Id);
            if (existingPayment != null)
            {
                throw new ValidationException("Invalid payment state.", new[]
                {
                    new FluentValidation.Results.ValidationFailure(nameof(request.Status), "Payment already exists for this ride.")
                });
            }

            var pricingRequest = new PricingCalculationRequest
            {
                RideId = ride.Id,
                PassengerId = ride.PassengerId,
                VehicleId = ride.VehicleId,
                PickupLatitude = ride.PickupLocationLatitude,
                PickupLongitude = ride.PickupLocationLongitude,
                DestinationLatitude = ride.DestinationLocationLatitude,
                DestinationLongitude = ride.DestinationLocationLongitude,
                RequestedAt = ride.RequestedAt,
                StartedAt = ride.StartedAt,
                CompletedAt = ride.CompletedAt,
                PassengerLoyaltyPoints = ride.Passenger?.Points ?? 0,
                DiscountCode = null,
                RequestedCurrency = PaymentCurrency.EUR
            };

            var pricingResult = await _pricingService.CalculateRidePricingAsync(pricingRequest, rideVehicle.VehicleType);

            var payment = new Payment
            {
                RideId = ride.Id,
                Amount = pricingResult.FinalAmount,
                Currency = PaymentCurrency.EUR,
                Status = PaymentStatus.Pending,
                BankTransactionReference = null,
                PaidAt = null,
                AppliedDiscountCode = null
            };

            await _paymentRepository.AddPayment(payment);
            ride.Payment = payment;

            _logger.LogInformation(
                "Temporary payment created for ride {RideId}. PassengerId: {PassengerId}, TempAmount: {TempAmount}, Currency: {Currency}, CreatedAt: {CreatedAt}.",
                ride.Id,
                ride.PassengerId,
                payment.Amount,
                payment.Currency,
                DateTime.UtcNow.AddHours(2));
        }

        if (request.Status == RideStatus.Cancelled && ride.Vehicle != null)
        {
            await _rideRepository.SetVehicleActiveState(ride.Vehicle.Id, true);
        }

        await _rideRepository.UpdateRide(ride);

        return _mapper.Map<RideResponse>(ride);
    }

    public async Task<RideResponse?> PayRideNow(int rideId, RidePayNowInputRequest request)
    {
        var validationResult = await _ridePayNowValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException("Invalid ride pay-now data.", validationResult.Errors);
        }

        var ride = await _rideRepository.GetRideById(rideId);
        if (ride == null)
        {
            return null;
        }

        if (ride.Status != RideStatus.Completed)
        {
            throw new ValidationException("Invalid ride status transition.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(ride.Status), "Ride must be completed before payment can be finalized.")
            });
        }

        var rideVehicle = ride.Vehicle ?? await _rideRepository.GetVehicleById(ride.VehicleId);
        if (rideVehicle == null)
        {
            throw new ValidationException("Invalid ride state.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(ride.VehicleId), "Vehicle for this ride could not be loaded.")
            });
        }

        var payment = await _paymentRepository.GetPaymentByRideId(ride.Id);
        if (payment == null)
        {
            throw new ValidationException("Invalid payment state.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(rideId), "No payment exists for this ride.")
            });
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            throw new ValidationException("Invalid payment state.", new[]
            {
                new FluentValidation.Results.ValidationFailure(nameof(payment.Status), "Only pending payments can be paid now.")
            });
        }

        var pricingRequest = new PricingCalculationRequest
        {
            RideId = ride.Id,
            PassengerId = ride.PassengerId,
            VehicleId = ride.VehicleId,
            PickupLatitude = ride.PickupLocationLatitude,
            PickupLongitude = ride.PickupLocationLongitude,
            DestinationLatitude = ride.DestinationLocationLatitude,
            DestinationLongitude = ride.DestinationLocationLongitude,
            RequestedAt = ride.RequestedAt,
            StartedAt = ride.StartedAt,
            CompletedAt = ride.CompletedAt,
            PassengerLoyaltyPoints = ride.Passenger?.Points ?? 0,
            DiscountCode = request.DiscountCode,
            RequestedCurrency = request.Currency!.Value
        };

        var pricingResult = await _pricingService.CalculateRidePricingAsync(pricingRequest, rideVehicle.VehicleType);

        payment.Amount = pricingResult.FinalAmount;
        payment.Currency = pricingResult.FinalCurrency;
        payment.Status = PaymentStatus.Succeeded;
        payment.BankTransactionReference = request.BankTransactionReference;
        payment.PaidAt = DateTime.UtcNow.AddHours(2);
        payment.AppliedDiscountCode = pricingResult.AppliedDiscountCode;

        await _paymentRepository.UpdatePayment(payment);
        ride.Payment = payment;

        if (!string.IsNullOrWhiteSpace(pricingResult.AppliedDiscountCode))
        {
            var discountCode = await _discountCodeRepository.GetByCodeAsync(pricingResult.AppliedDiscountCode);
            if (discountCode != null)
            {
                var usage = new DiscountCodeUsage
                {
                    DiscountCodeId = discountCode.Id,
                    PassengerId = ride.PassengerId,
                    RideId = ride.Id,
                    UsedAt = DateTime.UtcNow
                };
                await _discountCodeRepository.AddUsageAsync(usage);
            }
        }

        if (pricingResult.LoyaltyPointsConsumed > 0)
        {
            await _userRepository.DeductPassengerPointsAsync(ride.PassengerId, pricingResult.LoyaltyPointsConsumed);
        }

        if (ride.Passenger == null)
        {
            _logger.LogWarning("Skipping receipt PDF save for ride {RideId} because passenger data is missing.", ride.Id);
            return _mapper.Map<RideResponse>(ride);
        }

        try
        {
            var receiptPdf = _pdfReceiptService.BuildRideReceiptPdf(ride, payment, ride.Passenger);
            var receiptsDirectory = Path.Combine(_hostEnvironment.ContentRootPath, "Pdf_payments");
            Directory.CreateDirectory(receiptsDirectory);

            var receiptFileName = $"ride-{ride.Id}-receipt--{DateTime.UtcNow.AddHours(2):dd-MM-yyyy-HH'h'mm}.pdf";
            var receiptFilePath = Path.Combine(receiptsDirectory, receiptFileName);

            await File.WriteAllBytesAsync(receiptFilePath, receiptPdf);
            _logger.LogInformation("Saved receipt PDF for ride {RideId} to {ReceiptPath}.", ride.Id, receiptFilePath);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to save receipt PDF for ride {RideId}.", ride.Id);
        }

        return _mapper.Map<RideResponse>(ride);
    }
}
