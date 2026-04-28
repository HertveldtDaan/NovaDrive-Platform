using NovaDrive.Test.Factories;

namespace NovaDrive.Test.IntegrationTests;

public class UserRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly PostgresTestContainerFactory _factory = new();

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync() => _factory.DisposeAsync().AsTask();

    [Fact]
    public async Task AddUser_ThenGetById_ReturnsPersistedUser()
    {
        using var scope = _factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var user = new User
        {
            Email = $"user-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await userRepository.AddUser(user);

        var loaded = await userRepository.GetUserById(user.Id);

        loaded.Should().NotBeNull();
        loaded!.Email.Should().Be(user.Email);
        loaded.Role.Should().Be(UserRole.Admin);
    }

    [Fact]
    public async Task AddPassenger_ThenGetPassengerByUserId_ReturnsPersistedPassenger()
    {
        using var scope = _factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var user = new User
        {
            Email = $"passenger-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Passenger,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await userRepository.AddUser(user);

        var passenger = new Passenger
        {
            UserId = user.Id,
            FullName = "Test Passenger",
            HomeAddress = "Main Street 1",
            Points = 25,
            PreferredPaymentMethod = "Card"
        };

        await userRepository.AddPassenger(passenger);

        var loadedPassenger = await userRepository.GetPassengerByUserId(user.Id);

        loadedPassenger.Should().NotBeNull();
        loadedPassenger!.FullName.Should().Be("Test Passenger");
        loadedPassenger.Points.Should().Be(25);
    }

    [Fact]
    public async Task AddVehicle_ThenGetActiveVehicleIds_ReturnsVehicleId()
    {
        using var scope = _factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var user = new User
        {
            Email = $"vehicle-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Vehicle,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await userRepository.AddUser(user);

        var vehicle = new Vehicle
        {
            UserId = user.Id,
            Vin = $"VIN{Guid.NewGuid():N}"[..17],
            LicensePlate = "NV-TEST",
            Model = "NovaOne",
            VehicleType = VehicleType.Standard,
            BuildYear = 2025,
            IsActive = true
        };

        await userRepository.AddVehicle(vehicle);

        var activeVehicleIds = await userRepository.GetActiveVehicleIds();

        activeVehicleIds.Should().Contain(vehicle.Id);
    }

    [Fact]
    public async Task RemoveUser_DeletesPersistedUser()
    {
        using var scope = _factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var user = new User
        {
            Email = $"delete-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        await userRepository.AddUser(user);
        await userRepository.RemoveUser(user);

        var loaded = await userRepository.GetUserById(user.Id);

        loaded.Should().BeNull();
    }
}
