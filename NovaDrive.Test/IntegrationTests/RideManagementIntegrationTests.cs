using NovaDrive.Test.Factories;

namespace NovaDrive.Test.IntegrationTests;

public class RideRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly PostgresTestContainerFactory _factory = new();

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync() => _factory.DisposeAsync().AsTask();

    [Fact]
    public async Task AddRide_ThenGetById_ReturnsPersistedRide()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var rideRepository = scope.ServiceProvider.GetRequiredService<IRideRepository>();

        var passengerUser = new User
        {
            Email = $"passenger-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Passenger,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        var vehicleUser = new User
        {
            Email = $"vehicle-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Vehicle,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(passengerUser);
        dbContext.Users.Add(vehicleUser);
        await dbContext.SaveChangesAsync();

        var passenger = new Passenger
        {
            UserId = passengerUser.Id,
            FullName = "Passenger One",
            HomeAddress = "Main Street 1",
            Points = 0,
            PreferredPaymentMethod = "Card"
        };

        var vehicle = new Vehicle
        {
            UserId = vehicleUser.Id,
            Vin = $"VIN{Guid.NewGuid():N}"[..17],
            LicensePlate = "NV-RIDE",
            Model = "NovaOne",
            VehicleType = VehicleType.Standard,
            BuildYear = 2025,
            IsActive = true
        };

        dbContext.Passengers.Add(passenger);
        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        var ride = new Ride
        {
            PassengerId = passenger.Id,
            VehicleId = vehicle.Id,
            PickupLocationLatitude = 51.0,
            PickupLocationLongitude = 4.0,
            DestinationLocationLatitude = 51.1,
            DestinationLocationLongitude = 4.1,
            Status = RideStatus.Requested,
            RequestedAt = DateTime.UtcNow
        };

        await rideRepository.AddRide(ride);

        var loadedRide = await rideRepository.GetRideById(ride.Id);

        loadedRide.Should().NotBeNull();
        loadedRide!.PassengerId.Should().Be(passenger.Id);
        loadedRide.VehicleId.Should().Be(vehicle.Id);
        loadedRide.Status.Should().Be(RideStatus.Requested);
    }

    [Fact]
    public async Task SetVehicleActiveState_UpdatesVehicleAvailability()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var rideRepository = scope.ServiceProvider.GetRequiredService<IRideRepository>();

        var vehicleUser = new User
        {
            Email = $"vehicle-{Guid.NewGuid():N}@example.com",
            PasswordHash = "hash",
            Role = UserRole.Vehicle,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Users.Add(vehicleUser);
        await dbContext.SaveChangesAsync();

        var vehicle = new Vehicle
        {
            UserId = vehicleUser.Id,
            Vin = $"VIN{Guid.NewGuid():N}"[..17],
            LicensePlate = "NV-ACTIVE",
            Model = "NovaTwo",
            VehicleType = VehicleType.Standard,
            BuildYear = 2025,
            IsActive = true
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        await rideRepository.SetVehicleActiveState(vehicle.Id, false);

        var activeVehicles = await rideRepository.GetActiveVehicles();

        activeVehicles.Should().NotContain(v => v.Id == vehicle.Id);
    }
}
