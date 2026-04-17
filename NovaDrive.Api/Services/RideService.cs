#nullable enable

namespace NovaDrive.Api.Services;

public interface IRideService
{
    Task<ICollection<RideResponse>> GetAllRides();
    Task<RideResponse?> GetRideById(int id);
    Task<RideResponse> RequestRide(RideRequestInputRequest request);
    Task<RideResponse?> AssignVehicle(int rideId, AssignVehicleInputRequest request);
    Task<RideResponse?> UpdateRideStatus(int rideId, RideStatusUpdateInputRequest request);
}

public sealed class RideService(
    IRideRepository _rideRepository,
    IPaymentRepository _paymentRepository,
    IPdfReceiptService _pdfReceiptService,
    IReceiptEmailService _receiptEmailService,
    IMapper _mapper,
    IValidator<RideRequestInputRequest> _rideRequestValidator,
    IValidator<AssignVehicleInputRequest> _assignVehicleValidator,
    IValidator<RideStatusUpdateInputRequest> _rideStatusValidator) : IRideService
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

        var vehicle = await _rideRepository.GetClosestAvailableVehicle(request.PickupLocation);
        if (vehicle == null)
        {
            throw new KeyNotFoundException("No active vehicle is available at the moment.");
        }

        var ride = new Ride
        {
            PassengerId = passenger.Id,
            VehicleId = vehicle.Id,
            PickupLocation = request.PickupLocation,
            DestinationLocation = request.DestinationLocation,
            Status = RideStatus.Requested,
            RequestedAt = DateTime.UtcNow
        };

        await _rideRepository.AddRide(ride);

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

        ride.VehicleId = request.VehicleId;
        await _rideRepository.UpdateRide(ride);

        return _mapper.Map<RideResponse>(ride);
    }

    public async Task<RideResponse?> UpdateRideStatus(int rideId, RideStatusUpdateInputRequest request)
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
            ride.StartedAt = DateTime.UtcNow;
        }

        if (request.Status == RideStatus.Completed)
        {
            ride.CompletedAt = DateTime.UtcNow;

            var existingPayment = await _paymentRepository.GetPaymentByRideId(ride.Id);
            if (existingPayment != null)
            {
                throw new ValidationException("Invalid payment state.", new[]
                {
                    new FluentValidation.Results.ValidationFailure(nameof(request.Status), "Payment already exists for this ride.")
                });
            }

            var payment = new Payment
            {
                RideId = ride.Id,
                Amount = request.Amount!.Value,
                Currency = request.Currency!.Value,
                Status = request.PaymentStatus!.Value,
                BankTransactionReference = request.BankTransactionReference!,
                PaidAt = request.PaidAt ?? DateTime.UtcNow
            };

            await _paymentRepository.AddPayment(payment);
            ride.Payment = payment;

            if (payment.Status == PaymentStatus.Succeeded && ride.Passenger?.User?.Email is { Length: > 0 } passengerEmail)
            {
                var receiptPdf = _pdfReceiptService.BuildRideReceiptPdf(ride, payment, ride.Passenger);
                await _receiptEmailService.SendRideReceipt(passengerEmail, receiptPdf, $"ride-{ride.Id}-receipt.pdf");
            }
        }

        await _rideRepository.UpdateRide(ride);

        return _mapper.Map<RideResponse>(ride);
    }
}
