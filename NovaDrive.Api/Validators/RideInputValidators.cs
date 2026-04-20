#nullable enable

namespace NovaDrive.Api.Validators;

public sealed class RideRequestInputRequestValidator : AbstractValidator<RideRequestInputRequest>
{
    public RideRequestInputRequestValidator()
    {
        RuleFor(request => request.PassengerId)
            .GreaterThan(0).WithMessage("PassengerId must be greater than 0.");

        RuleFor(request => request.PickupLocationLatitude)
            .NotNull().WithMessage("PickupLocationLatitude is required.")
            .InclusiveBetween(-90d, 90d).WithMessage("PickupLocationLatitude must be between -90 and 90.");

        RuleFor(request => request.PickupLocationLongitude)
            .NotNull().WithMessage("PickupLocationLongitude is required.")
            .InclusiveBetween(-180d, 180d).WithMessage("PickupLocationLongitude must be between -180 and 180.");

        RuleFor(request => request.DestinationLocationLatitude)
            .NotNull().WithMessage("DestinationLocationLatitude is required.")
            .InclusiveBetween(-90d, 90d).WithMessage("DestinationLocationLatitude must be between -90 and 90.");

        RuleFor(request => request.DestinationLocationLongitude)
            .NotNull().WithMessage("DestinationLocationLongitude is required.")
            .InclusiveBetween(-180d, 180d).WithMessage("DestinationLocationLongitude must be between -180 and 180.");
    }
}

public sealed class AssignVehicleInputRequestValidator : AbstractValidator<AssignVehicleInputRequest>
{
    public AssignVehicleInputRequestValidator()
    {
        RuleFor(request => request.VehicleId)
            .GreaterThan(0).WithMessage("VehicleId must be greater than 0.");
    }
}

public sealed class RideStatusUpdateInputRequestValidator : AbstractValidator<RideStatusUpdateInputRequest>
{
    public RideStatusUpdateInputRequestValidator()
    {
        RuleFor(request => request.Status)
            .IsInEnum().WithMessage("Invalid ride status.");

        RuleFor(request => request.Currency)
            .NotNull().WithMessage("Currency is required when completing a ride.")
            .When(request => request.Status == RideStatus.Completed);

        RuleFor(request => request.PaymentStatus)
            .NotNull().WithMessage("PaymentStatus is required when completing a ride.")
            .When(request => request.Status == RideStatus.Completed);

        RuleFor(request => request.BankTransactionReference)
            .NotEmpty().WithMessage("BankTransactionReference is required when completing a ride.")
            .MaximumLength(120).WithMessage("BankTransactionReference must be 120 characters or less.")
            .When(request => request.Status == RideStatus.Completed);

        RuleFor(request => request.DiscountCode)
            .MaximumLength(50).WithMessage("DiscountCode must be 50 characters or less.")
            .Matches(@"^[A-Z0-9]+$").WithMessage("DiscountCode must contain only uppercase letters and numbers.")
            .When(request => !string.IsNullOrWhiteSpace(request.DiscountCode));
    }
}
