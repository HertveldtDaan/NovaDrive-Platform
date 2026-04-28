using AutoMapper;

namespace NovaDrive.Test.UnitTests;

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IMapper> _mapper = new();
    private readonly Mock<IValidator<UserInputRequest>> _validator = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _validator
            .Setup(validator => validator.ValidateAsync(It.IsAny<UserInputRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        _service = new UserService(_userRepository.Object, _mapper.Object, _validator.Object);
    }

    [Fact]
    public async Task GetUserById_WithExistingUser_ReturnsMappedResponse()
    {
        var user = new User
        {
            Id = 1,
            Email = "user@example.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            CreatedAt = DateTime.UtcNow,
            LastLoginAt = DateTime.UtcNow
        };

        var response = new UserResponse
        {
            Id = 1,
            Email = user.Email,
            Role = user.Role,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        };

        _userRepository.Setup(repository => repository.GetUserById(1)).ReturnsAsync(user);
        _mapper.Setup(mapper => mapper.Map<UserResponse>(user)).Returns(response);

        var result = await _service.GetUserById(1);

        result.Should().NotBeNull();
        result!.Email.Should().Be("user@example.com");
        _userRepository.Verify(repository => repository.GetUserById(1), Times.Once);
    }

    [Fact]
    public async Task CreateUser_WithPassengerProfile_CreatesPassengerAndReturnsResponse()
    {
        var request = new UserInputRequest
        {
            Email = "passenger@example.com",
            PasswordHash = "hash",
            Role = UserRole.Passenger,
            LastLoginAt = DateTime.UtcNow,
            PassengerProfile = new PassengerProfileRequest
            {
                FullName = "Test Passenger",
                HomeAddress = "Main Street 1",
                Points = 10,
                PreferredPaymentMethod = "Card"
            }
        };

        var mappedResponse = new UserResponse
        {
            Id = 7,
            Email = request.Email,
            Role = request.Role,
            LastLoginAt = request.LastLoginAt,
            CreatedAt = DateTime.UtcNow
        };

        _userRepository.Setup(repository => repository.AddUser(It.IsAny<User>()))
            .Callback<User>(user => user.Id = 7)
            .Returns(Task.CompletedTask);
        _userRepository.Setup(repository => repository.AddPassenger(It.IsAny<Passenger>())).Returns(Task.CompletedTask);
        _mapper.Setup(mapper => mapper.Map<UserResponse>(It.IsAny<User>())).Returns(mappedResponse);

        var result = await _service.CreateUser(request);

        result.Email.Should().Be("passenger@example.com");
        _userRepository.Verify(repository => repository.AddPassenger(It.IsAny<Passenger>()), Times.Once);
        _userRepository.Verify(repository => repository.AddUser(It.IsAny<User>()), Times.Once);
    }

    [Fact]
    public async Task CreateUser_WithInvalidRequest_ThrowsValidationException()
    {
        _validator
            .Setup(validator => validator.ValidateAsync(It.IsAny<UserInputRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(new[]
            {
                new ValidationFailure(nameof(UserInputRequest.Email), "Email is required.")
            }));

        var request = new UserInputRequest
        {
            Email = string.Empty,
            PasswordHash = "hash",
            Role = UserRole.Admin,
            LastLoginAt = DateTime.UtcNow
        };

        var exception = await Record.ExceptionAsync(() => _service.CreateUser(request));

        exception.Should().BeOfType<ValidationException>();
    }

    [Fact]
    public async Task DeleteUser_WithExistingUser_RemovesRelatedEntities()
    {
        var user = new User { Id = 1, Email = "user@example.com", PasswordHash = "hash", Role = UserRole.Passenger };
        var passenger = new Passenger
        {
            Id = 11,
            UserId = 1,
            FullName = "Test Passenger",
            HomeAddress = "Main Street 1",
            Points = 0,
            PreferredPaymentMethod = "Card"
        };

        _userRepository.Setup(repository => repository.GetUserForUpdate(1)).ReturnsAsync(user);
        _userRepository.Setup(repository => repository.GetPassengerByUserId(1)).ReturnsAsync(passenger);
        _userRepository.Setup(repository => repository.GetVehicleByUserId(1)).ReturnsAsync((Vehicle?)null);
        _userRepository.Setup(repository => repository.RemovePassenger(passenger)).Returns(Task.CompletedTask);
        _userRepository.Setup(repository => repository.RemoveUser(user)).Returns(Task.CompletedTask);

        var result = await _service.DeleteUser(1);

        result.Should().BeTrue();
        _userRepository.Verify(repository => repository.RemovePassenger(passenger), Times.Once);
        _userRepository.Verify(repository => repository.RemoveUser(user), Times.Once);
    }
}
