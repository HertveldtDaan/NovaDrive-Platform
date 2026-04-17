#nullable enable

namespace NovaDrive.Api.Validators;

public sealed class RideRequestInputRequestValidator : AbstractValidator<RideRequestInputRequest>
{
    public RideRequestInputRequestValidator()
    {
        RuleFor(request => request.PassengerId)
            .GreaterThan(0).WithMessage("PassengerId must be greater than 0.");

        RuleFor(request => request.PickupLocation)
            .NotEmpty().WithMessage("PickupLocation is required.")
            .MaximumLength(200).WithMessage("PickupLocation must be 200 characters or less.");

        RuleFor(request => request.DestinationLocation)
            .NotEmpty().WithMessage("DestinationLocation is required.")
            .MaximumLength(200).WithMessage("DestinationLocation must be 200 characters or less.");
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

        RuleFor(request => request.Amount)
            .NotNull().WithMessage("Amount is required when completing a ride.")
            .GreaterThan(0).WithMessage("Amount must be greater than 0 when completing a ride.")
            .When(request => request.Status == RideStatus.Completed);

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
    }
}
