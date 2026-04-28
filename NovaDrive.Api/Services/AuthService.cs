namespace NovaDrive.Api.Services;

public interface IAuthService
{
    Task<AuthPassengerResponse> RegisterPassenger(RegisterPassengerRequest request);
    Task<ClaimsPrincipal?> Login(LoginRequest request);
    Task<Passenger?> GetAuthenticatedPassenger(ClaimsPrincipal principal);
}

public class AuthService(
    IUserRepository _userRepository,
    IPasswordHasher<User> _passwordHasher) : IAuthService
{
    public async Task<AuthPassengerResponse> RegisterPassenger(RegisterPassengerRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var existingUser = await _userRepository.GetUserByEmail(email);
        if (existingUser != null)
        {
            throw new InvalidOperationException("Email is already in use.");
        }

        var user = new User
        {
            Email = email,
            Role = UserRole.Passenger,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        // Eerst de user opslaan zodat we een ID hebben
        await _userRepository.AddUser(user);

        var passenger = new Passenger
        {
            UserId = user.Id,
            FullName = request.FullName,
            HomeAddress = request.HomeAddress,
            PreferredPaymentMethod = request.PreferredPaymentMethod,
            Points = 0
        };

        await _userRepository.AddPassenger(passenger);

        return new AuthPassengerResponse(
            Id: passenger.Id,
            FullName: passenger.FullName,
            HomeAddress: passenger.HomeAddress,
            Points: passenger.Points,
            PreferredPaymentMethod: passenger.PreferredPaymentMethod,
            Email: user.Email
        );
    }

    public async Task<ClaimsPrincipal?> Login(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _userRepository.GetUserByEmail(email);
        if (user == null)
        {
            return null; // Niet gevonden
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return null; // Wachtwoord klopt niet
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _userRepository.UpdateUser(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, BearerTokenDefaults.AuthenticationScheme));
    }

    public async Task<Passenger?> GetAuthenticatedPassenger(ClaimsPrincipal principal)
    {
        var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return null;
        }
        return await _userRepository.GetPassengerByUserId(userId);
    }
}