#nullable enable

namespace NovaDrive.Api.Validators;

public sealed class MaintenanceInputRequestValidator : AbstractValidator<MaintenanceInputRequest>
{
    public MaintenanceInputRequestValidator()
    {
        RuleFor(request => request.VehicleId)
            .GreaterThan(0).WithMessage("VehicleId must be greater than 0.");

        RuleFor(request => request.ServiceDate)
            .NotEqual(default(DateTime)).WithMessage("ServiceDate is required.");

        RuleFor(request => request.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(500).WithMessage("Description must be 500 characters or less.");

        RuleFor(request => request.TechnicianName)
            .NotEmpty().WithMessage("TechnicianName is required.")
            .MaximumLength(120).WithMessage("TechnicianName must be 120 characters or less.");

        RuleFor(request => request.Cost)
            .GreaterThanOrEqualTo(0m).WithMessage("Cost must be 0 or greater.");

        RuleFor(request => request.NextServiceMileage)
            .GreaterThanOrEqualTo(0).WithMessage("NextServiceMileage must be 0 or greater.");
    }
}

public sealed class SupportTicketInputRequestValidator : AbstractValidator<SupportTicketInputRequest>
{
    public SupportTicketInputRequestValidator()
    {
        RuleFor(request => request.PassengerId)
            .GreaterThan(0).WithMessage("PassengerId must be greater than 0.");

        RuleFor(request => request.Subject)
            .NotEmpty().WithMessage("Subject is required.")
            .MaximumLength(200).WithMessage("Subject must be 200 characters or less.");

        RuleFor(request => request.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(2000).WithMessage("Description must be 2000 characters or less.");

        RuleFor(request => request.Priority)
            .IsInEnum().WithMessage("Invalid support ticket priority.");

        RuleFor(request => request.Status)
            .IsInEnum().WithMessage("Invalid support ticket status.");
    }
}

public sealed class SupportTicketPriorityValidator : AbstractValidator<SupportTicketPriority>
{
    public SupportTicketPriorityValidator()
    {
        RuleFor(priority => priority)
            .IsInEnum().WithMessage("Invalid support ticket priority.");
    }
}

public sealed class SupportTicketStatusValidator : AbstractValidator<SupportTicketStatus>
{
    public SupportTicketStatusValidator()
    {
        RuleFor(status => status)
            .IsInEnum().WithMessage("Invalid support ticket status.");
    }
}
