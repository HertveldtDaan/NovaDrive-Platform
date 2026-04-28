using NovaDrive.Test.Factories;

namespace NovaDrive.Test.IntegrationTests;

public class PaymentRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly PostgresTestContainerFactory _factory = new();

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync() => _factory.DisposeAsync().AsTask();

    [Fact]
    public async Task AddPayment_ThenGetByRideId_ReturnsPersistedPayment()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var paymentRepository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();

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
            LicensePlate = "NV-PAY",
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
            Status = RideStatus.Completed,
            RequestedAt = DateTime.UtcNow,
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            CompletedAt = DateTime.UtcNow
        };

        dbContext.Rides.Add(ride);
        await dbContext.SaveChangesAsync();

        var payment = new Payment
        {
            RideId = ride.Id,
            Amount = 42.50m,
            Currency = PaymentCurrency.EUR,
            Status = PaymentStatus.Pending,
            BankTransactionReference = "TX-123"
        };

        await paymentRepository.AddPayment(payment);

        var loadedPayment = await paymentRepository.GetPaymentByRideId(ride.Id);

        loadedPayment.Should().NotBeNull();
        loadedPayment!.Amount.Should().Be(42.50m);
        loadedPayment.Status.Should().Be(PaymentStatus.Pending);
    }

    [Fact]
    public async Task UpdatePayment_PersistsStatusChange()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var paymentRepository = scope.ServiceProvider.GetRequiredService<IPaymentRepository>();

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
            FullName = "Passenger Two",
            HomeAddress = "Main Street 2",
            Points = 0,
            PreferredPaymentMethod = "Card"
        };

        var vehicle = new Vehicle
        {
            UserId = vehicleUser.Id,
            Vin = $"VIN{Guid.NewGuid():N}"[..17],
            LicensePlate = "NV-PAY2",
            Model = "NovaTwo",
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
            Status = RideStatus.Completed,
            RequestedAt = DateTime.UtcNow,
            StartedAt = DateTime.UtcNow.AddMinutes(-10),
            CompletedAt = DateTime.UtcNow
        };

        dbContext.Rides.Add(ride);
        await dbContext.SaveChangesAsync();

        var payment = new Payment
        {
            RideId = ride.Id,
            Amount = 30m,
            Currency = PaymentCurrency.EUR,
            Status = PaymentStatus.Pending
        };

        await paymentRepository.AddPayment(payment);

        payment.Status = PaymentStatus.Succeeded;
        payment.PaidAt = DateTime.UtcNow;
        await paymentRepository.UpdatePayment(payment);

        var loadedPayment = await paymentRepository.GetPaymentByRideId(ride.Id);

        loadedPayment.Should().NotBeNull();
        loadedPayment!.Status.Should().Be(PaymentStatus.Succeeded);
        loadedPayment.PaidAt.Should().NotBeNull();
    }
}
