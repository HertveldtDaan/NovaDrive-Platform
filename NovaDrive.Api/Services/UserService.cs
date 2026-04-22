#nullable enable

namespace NovaDrive.Api.Services;

public interface IUserService
{
    Task<ICollection<UserResponse>> GetAllUsers();
    Task<UserResponse?> GetUserById(int id);
    Task<UserResponse> CreateUser(UserInputRequest request);
    Task<UserResponse?> UpdateUser(int id, UserInputRequest request);
    Task<bool> DeleteUser(int id);
    Task<ICollection<int>> GetActiveVehicleIds();
}

public class UserService(IUserRepository _userRepository, IMapper _mapper, IValidator<UserInputRequest> _userInputValidator) : IUserService
{
    public async Task<ICollection<UserResponse>> GetAllUsers()
    {
        var users = await _userRepository.GetAllUsers();

        return users
            .Select(BuildUserResponse)
            .ToList();
    }

    public async Task<UserResponse?> GetUserById(int id)
    {
        var user = await _userRepository.GetUserById(id);

        if (user == null)
        {
            return null;
        }

        return BuildUserResponse(user);
    }

    public async Task<UserResponse> CreateUser(UserInputRequest request)
    {
        var validationResult = await _userInputValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException("Invalid user data.", validationResult.Errors);
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = request.PasswordHash,
            Role = request.Role,
            LastLoginAt = request.LastLoginAt,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddUser(user);

        Passenger? passengerProfile = null;
        Vehicle? vehicleProfile = null;

        if (request.Role == UserRole.Passenger)
        {
            passengerProfile = new Passenger
            {
                UserId = user.Id,
                FullName = request.PassengerProfile!.FullName,
                HomeAddress = request.PassengerProfile.HomeAddress,
                Points = request.PassengerProfile.Points,
                PreferredPaymentMethod = request.PassengerProfile.PreferredPaymentMethod
            };

            await _userRepository.AddPassenger(passengerProfile);
        }
        else if (request.Role == UserRole.Vehicle)
        {
            vehicleProfile = new Vehicle
            {
                UserId = user.Id,
                Vin = request.VehicleProfile!.Vin,
                LicensePlate = request.VehicleProfile.LicensePlate,
                Model = request.VehicleProfile.Model,
                VehicleType = request.VehicleProfile.VehicleType,
                BuildYear = request.VehicleProfile.BuildYear,
                IsActive = request.VehicleProfile.IsActive
            };

            await _userRepository.AddVehicle(vehicleProfile);
        }

        user.PassengerProfile = passengerProfile;
        user.VehicleProfile = vehicleProfile;

        return BuildUserResponse(user);
    }

    public async Task<UserResponse?> UpdateUser(int id, UserInputRequest request)
    {
        request.Id = id;

        var validationResult = await _userInputValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException("Invalid user data.", validationResult.Errors);
        }

        var user = await _userRepository.GetUserForUpdate(id);
        if (user == null)
        {
            return null;
        }

        var existingPassengerProfile = await _userRepository.GetPassengerByUserId(id);
        var existingVehicleProfile = await _userRepository.GetVehicleByUserId(id);

        user.Email = request.Email;
        user.PasswordHash = request.PasswordHash;
        user.Role = request.Role;
        user.LastLoginAt = request.LastLoginAt;

        Passenger? passengerProfile = existingPassengerProfile;
        Vehicle? vehicleProfile = existingVehicleProfile;

        if (request.Role == UserRole.Admin)
        {
            if (existingPassengerProfile != null)
            {
                await _userRepository.RemovePassenger(existingPassengerProfile);
                passengerProfile = null;
            }

            if (existingVehicleProfile != null)
            {
                await _userRepository.RemoveVehicle(existingVehicleProfile);
                vehicleProfile = null;
            }
        }
        else if (request.Role == UserRole.Passenger)
        {
            if (existingVehicleProfile != null)
            {
                await _userRepository.RemoveVehicle(existingVehicleProfile);
                vehicleProfile = null;
            }

            if (existingPassengerProfile == null)
            {
                passengerProfile = new Passenger
                {
                    UserId = user.Id,
                    FullName = request.PassengerProfile!.FullName,
                    HomeAddress = request.PassengerProfile.HomeAddress,
                    Points = request.PassengerProfile.Points,
                    PreferredPaymentMethod = request.PassengerProfile.PreferredPaymentMethod
                };

                await _userRepository.AddPassenger(passengerProfile);
            }
            else
            {
                existingPassengerProfile.FullName = request.PassengerProfile!.FullName;
                existingPassengerProfile.HomeAddress = request.PassengerProfile.HomeAddress;
                existingPassengerProfile.Points = request.PassengerProfile.Points;
                existingPassengerProfile.PreferredPaymentMethod = request.PassengerProfile.PreferredPaymentMethod;
            }
        }
        else if (request.Role == UserRole.Vehicle)
        {
            if (existingPassengerProfile != null)
            {
                await _userRepository.RemovePassenger(existingPassengerProfile);
                passengerProfile = null;
            }

            if (existingVehicleProfile == null)
            {
                vehicleProfile = new Vehicle
                {
                    UserId = user.Id,
                    Vin = request.VehicleProfile!.Vin,
                    LicensePlate = request.VehicleProfile.LicensePlate,
                    Model = request.VehicleProfile.Model,
                    VehicleType = request.VehicleProfile.VehicleType,
                    BuildYear = request.VehicleProfile.BuildYear,
                    IsActive = request.VehicleProfile.IsActive
                };

                await _userRepository.AddVehicle(vehicleProfile);
            }
            else
            {
                existingVehicleProfile.Vin = request.VehicleProfile!.Vin;
                existingVehicleProfile.LicensePlate = request.VehicleProfile.LicensePlate;
                existingVehicleProfile.Model = request.VehicleProfile.Model;
                existingVehicleProfile.VehicleType = request.VehicleProfile.VehicleType;
                existingVehicleProfile.BuildYear = request.VehicleProfile.BuildYear;
                existingVehicleProfile.IsActive = request.VehicleProfile.IsActive;
            }
        }

        await _userRepository.UpdateUser(user);

        user.PassengerProfile = passengerProfile;
        user.VehicleProfile = vehicleProfile;

        return BuildUserResponse(user);
    }

    public async Task<bool> DeleteUser(int id)
    {
        var existingUser = await _userRepository.GetUserForUpdate(id);
        if (existingUser == null)
        {
            return false;
        }

        var passengerProfile = await _userRepository.GetPassengerByUserId(id);
        var vehicleProfile = await _userRepository.GetVehicleByUserId(id);

        if (passengerProfile != null)
        {
            await _userRepository.RemovePassenger(passengerProfile);
        }

        if (vehicleProfile != null)
        {
            await _userRepository.RemoveVehicle(vehicleProfile);
        }

        await _userRepository.RemoveUser(existingUser);
        return true;
    }

    private UserResponse BuildUserResponse(User user)
    {
        var response = _mapper.Map<UserResponse>(user);

        if (user.Role == UserRole.Passenger && user.PassengerProfile != null)
        {
            response.PassengerProfile = _mapper.Map<PassengerProfileResponse>(user.PassengerProfile);
        }

        if (user.Role == UserRole.Vehicle && user.VehicleProfile != null)
        {
            response.VehicleProfile = _mapper.Map<VehicleProfileResponse>(user.VehicleProfile);
        }

        return response;
    }

    public async Task<ICollection<int>> GetActiveVehicleIds()
    {
        return await _userRepository.GetActiveVehicleIds();
    }
}