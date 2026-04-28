namespace NovaDrive.Test.UnitTests;

public class OperationsServiceTests
{
    private readonly Mock<IMaintenanceRepository> _maintenanceRepository = new();
    private readonly Mock<ISupportTicketRepository> _supportTicketRepository = new();
    private readonly Mock<ILogger<OperationsService>> _logger = new();
    private readonly OperationsService _service;

    public OperationsServiceTests()
    {
        _service = new OperationsService(
            _maintenanceRepository.Object,
            _supportTicketRepository.Object,
            _logger.Object);
    }

    [Fact]
    public async Task GetAllMaintenances_ReturnsRepositoryResults()
    {
        var expected = new List<Maintenance>
        {
            new()
            {
                Id = 1,
                VehicleId = 10,
                ServiceDate = DateTime.UtcNow,
                Description = "Oil change",
                TechnicianName = "Alex",
                Cost = 50m,
                NextServiceMileage = 10000
            }
        };

        _maintenanceRepository.Setup(repository => repository.GetAllMaintenances())
            .ReturnsAsync(expected);

        var result = await _service.GetAllMaintenances();

        result.Should().HaveCount(1);
        result.First().Description.Should().Be("Oil change");
    }

    [Fact]
    public async Task AddMaintenance_DelegatesToRepository()
    {
        var maintenance = new Maintenance
        {
            VehicleId = 10,
            ServiceDate = DateTime.UtcNow,
            Description = "Brake inspection",
            TechnicianName = "Jordan",
            Cost = 80m,
            NextServiceMileage = 12000
        };

        _maintenanceRepository
            .Setup(repository => repository.AddMaintenance(maintenance))
            .Returns(Task.CompletedTask);

        await _service.AddMaintenance(maintenance);

        _maintenanceRepository.Verify(repository => repository.AddMaintenance(maintenance), Times.Once);
    }

    [Fact]
    public async Task UpdateSupportTicketStatus_DelegatesToRepository()
    {
        _supportTicketRepository
            .Setup(repository => repository.UpdateSupportTicketStatus(5, SupportTicketStatus.Resolved))
            .Returns(Task.CompletedTask);

        await _service.UpdateSupportTicketStatus(5, SupportTicketStatus.Resolved);

        _supportTicketRepository.Verify(repository => repository.UpdateSupportTicketStatus(5, SupportTicketStatus.Resolved), Times.Once);
    }
}
