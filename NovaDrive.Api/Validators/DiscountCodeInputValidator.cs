#nullable enable

namespace NovaDrive.Api.Validators;

public sealed class DiscountCodeInputRequestValidator : AbstractValidator<DiscountCodeInputRequest>
{
    public DiscountCodeInputRequestValidator()
    {
        RuleFor(request => request.Code)
            .NotEmpty().WithMessage("Code is required.")
            .MaximumLength(50).WithMessage("Code must be 50 characters or less.")
            .Matches("^[A-Z0-9]+$").WithMessage("Code must contain only uppercase letters and numbers.");

        RuleFor(request => request.Type)
            .IsInEnum().WithMessage("Invalid discount type.");

        RuleFor(request => request.Value)
            .GreaterThan(0m).WithMessage("Value must be greater than 0.");

        RuleFor(request => request.ExpiryDate)
            .Must(date => date > DateTime.UtcNow)
            .WithMessage("ExpiryDate must be in the future.");

        RuleFor(request => request.MinimumRideValue)
            .GreaterThanOrEqualTo(0m).WithMessage("MinimumRideValue must be 0 or greater.");
    }
}
