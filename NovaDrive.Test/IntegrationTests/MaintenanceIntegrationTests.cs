using NovaDrive.Test.Factories;

namespace NovaDrive.Test.IntegrationTests;

public class MaintenanceRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly PostgresTestContainerFactory _factory = new();

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync() => _factory.DisposeAsync().AsTask();

    [Fact]
    public async Task AddMaintenance_ThenGetById_ReturnsPersistedMaintenance()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var maintenanceRepository = scope.ServiceProvider.GetRequiredService<IMaintenanceRepository>();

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
            LicensePlate = "NV-MAINT",
            Model = "NovaOne",
            VehicleType = VehicleType.Standard,
            BuildYear = 2025,
            IsActive = true
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        var maintenance = new Maintenance
        {
            VehicleId = vehicle.Id,
            ServiceDate = DateTime.UtcNow.AddDays(1),
            Description = "Oil change",
            TechnicianName = "Alex",
            Cost = 120m,
            NextServiceMileage = 20000
        };

        await maintenanceRepository.AddMaintenance(maintenance);

        var loaded = await maintenanceRepository.GetMaintenanceById(maintenance.Id);

        loaded.Should().NotBeNull();
        loaded!.Description.Should().Be("Oil change");
        loaded.VehicleId.Should().Be(vehicle.Id);
    }

    [Fact]
    public async Task AddMaintenance_WithoutVehicle_ThrowsKeyNotFoundException()
    {
        using var scope = _factory.Services.CreateScope();
        var maintenanceRepository = scope.ServiceProvider.GetRequiredService<IMaintenanceRepository>();

        var maintenance = new Maintenance
        {
            VehicleId = 999999,
            ServiceDate = DateTime.UtcNow.AddDays(1),
            Description = "Oil change",
            TechnicianName = "Alex",
            Cost = 120m,
            NextServiceMileage = 20000
        };

        var exception = await Record.ExceptionAsync(() => maintenanceRepository.AddMaintenance(maintenance));

        exception.Should().BeOfType<KeyNotFoundException>();
    }

    [Fact]
    public async Task DeleteMaintenance_RemovesPersistedMaintenance()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var maintenanceRepository = scope.ServiceProvider.GetRequiredService<IMaintenanceRepository>();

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
            LicensePlate = "NV-MAINT2",
            Model = "NovaTwo",
            VehicleType = VehicleType.Standard,
            BuildYear = 2025,
            IsActive = true
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        var maintenance = new Maintenance
        {
            VehicleId = vehicle.Id,
            ServiceDate = DateTime.UtcNow.AddDays(1),
            Description = "Brake inspection",
            TechnicianName = "Jordan",
            Cost = 80m,
            NextServiceMileage = 18000
        };

        await maintenanceRepository.AddMaintenance(maintenance);
        await maintenanceRepository.DeleteMaintenance(maintenance.Id);

        (await maintenanceRepository.GetMaintenanceById(maintenance.Id)).Should().BeNull();
    }
}
