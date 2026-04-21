#nullable enable

namespace NovaDrive.Api.Validators;

public class UserInputRequestValidator : AbstractValidator<UserInputRequest>
{
    private readonly NovaDriveDbContext _context;

    public UserInputRequestValidator(NovaDriveDbContext context)
    {
        _context = context;

        RuleFor(request => request.Role)
            .IsInEnum().WithMessage("Invalid user role.");

        RuleFor(request => request.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email format is invalid.")
            .MustAsync(async (request, email, cancellationToken) =>
            {
                var currentUserId = request.Id.GetValueOrDefault();

                var exists = await _context.Set<User>()
                    .AsNoTracking()
                    .AnyAsync(user => user.Email == email && user.Id != currentUserId, cancellationToken);

                return !exists;
            })
            .WithMessage("Email is already in use.");

        RuleFor(request => request.PasswordHash)
            .NotEmpty().WithMessage("PasswordHash is required.");

        RuleFor(request => request.PassengerProfile)
            .Null().WithMessage("Admin users must not include passengerProfile.")
            .When(request => request.Role == UserRole.Admin);

        RuleFor(request => request.VehicleProfile)
            .Null().WithMessage("Admin users must not include vehicleProfile.")
            .When(request => request.Role == UserRole.Admin);

        RuleFor(request => request.PassengerProfile)
            .NotNull().WithMessage("Passenger users require passengerProfile.")
            .When(request => request.Role == UserRole.Passenger);

        RuleFor(request => request.VehicleProfile)
            .Null().WithMessage("Passenger users must not include vehicleProfile.")
            .When(request => request.Role == UserRole.Passenger);

        RuleFor(request => request.VehicleProfile)
            .NotNull().WithMessage("Vehicle users require vehicleProfile.")
            .When(request => request.Role == UserRole.Vehicle);

        RuleFor(request => request.PassengerProfile)
            .Null().WithMessage("Vehicle users must not include passengerProfile.")
            .When(request => request.Role == UserRole.Vehicle);

        RuleFor(request => request.VehicleProfile!.Vin)
            .NotEmpty().WithMessage("Vehicle vin is required.")
            .MustAsync(async (request, vin, cancellationToken) =>
            {
                var currentUserId = request.Id.GetValueOrDefault();

                var exists = await _context.Vehicles
                    .AsNoTracking()
                    .AnyAsync(vehicle => vehicle.Vin == vin && vehicle.UserId != currentUserId, cancellationToken);

                return !exists;
            })
            .WithMessage("Vehicle vin is already in use.")
            .When(request => request.Role == UserRole.Vehicle && request.VehicleProfile != null);

        RuleFor(request => request.VehicleProfile!.LicensePlate)
            .NotEmpty().WithMessage("Vehicle licensePlate is required.")
            .MustAsync(async (request, licensePlate, cancellationToken) =>
            {
                var currentUserId = request.Id.GetValueOrDefault();

                var exists = await _context.Vehicles
                    .AsNoTracking()
                    .AnyAsync(vehicle => vehicle.LicensePlate == licensePlate && vehicle.UserId != currentUserId, cancellationToken);

                return !exists;
            })
            .WithMessage("Vehicle licensePlate is already in use.")
            .When(request => request.Role == UserRole.Vehicle && request.VehicleProfile != null);

        RuleFor(request => request.PassengerProfile!)
            .SetValidator(new PassengerProfileRequestValidator())
            .When(request => request.Role == UserRole.Passenger && request.PassengerProfile != null);

        RuleFor(request => request.VehicleProfile!)
            .SetValidator(new VehicleProfileRequestValidator())
            .When(request => request.Role == UserRole.Vehicle && request.VehicleProfile != null);
    }
}

public class PassengerProfileRequestValidator : AbstractValidator<PassengerProfileRequest>
{
    public PassengerProfileRequestValidator()
    {
        RuleFor(profile => profile.FullName)
            .NotEmpty().WithMessage("Passenger fullName is required.");

        RuleFor(profile => profile.HomeAddress)
            .NotEmpty().WithMessage("Passenger homeAddress is required.");

        RuleFor(profile => profile.Points)
            .GreaterThanOrEqualTo(0).WithMessage("Passenger points must be 0 or higher.");

        RuleFor(profile => profile.PreferredPaymentMethod)
            .NotEmpty().WithMessage("Passenger preferredPaymentMethod is required.");
    }
}

public class VehicleProfileRequestValidator : AbstractValidator<VehicleProfileRequest>
{
    public VehicleProfileRequestValidator()
    {
        RuleFor(profile => profile.Vin)
            .NotEmpty().WithMessage("Vehicle vin is required.");

        RuleFor(profile => profile.LicensePlate)
            .NotEmpty().WithMessage("Vehicle licensePlate is required.");

        RuleFor(profile => profile.Model)
            .NotEmpty().WithMessage("Vehicle model is required.");

        RuleFor(profile => profile.VehicleType)
            .IsInEnum().WithMessage("Invalid vehicle type.");

        RuleFor(profile => profile.BuildYear)
            .GreaterThanOrEqualTo(1900).WithMessage("Vehicle buildYear must be at least 1900.")
            .LessThanOrEqualTo(DateTime.UtcNow.Year + 1).WithMessage("Vehicle buildYear is invalid.");
    }
}