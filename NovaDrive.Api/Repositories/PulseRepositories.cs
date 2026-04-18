#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IPulseTelemetryRepository
{
    Task InsertManyAsync(IReadOnlyCollection<TelemetryDocument> telemetryPoints, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<TelemetryDocument>> GetRecentByVehicleIdAsync(string vehicleId, int count, CancellationToken cancellationToken = default);
    Task<TelemetryDocument?> GetLatestByVehicleIdAsync(string vehicleId, CancellationToken cancellationToken = default);
}

public interface IPulseDiagnosticRepository
{
    Task InsertManyAsync(IReadOnlyCollection<SensorDiagnosticDocument> diagnostics, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<SensorDiagnosticDocument>> GetRecentByVehicleIdAsync(string vehicleId, int count, CancellationToken cancellationToken = default);
    Task<SensorDiagnosticDocument?> GetLatestByVehicleIdAsync(string vehicleId, CancellationToken cancellationToken = default);
}

public sealed class PulseTelemetryRepository : IPulseTelemetryRepository
{
    private readonly IMongoCollection<TelemetryDocument> _telemetryCollection;

    public PulseTelemetryRepository(IMongoDatabase database, IOptions<MongoSettings> mongoSettings)
    {
        var settings = mongoSettings.Value;
        _telemetryCollection = database.GetCollection<TelemetryDocument>(settings.TelemetryCollection);

        _telemetryCollection.Indexes.CreateMany(new[]
        {
            new CreateIndexModel<TelemetryDocument>(Builders<TelemetryDocument>.IndexKeys.Ascending(x => x.VehicleId)),
            new CreateIndexModel<TelemetryDocument>(Builders<TelemetryDocument>.IndexKeys.Descending(x => x.TimestampUtc))
        });
    }

    public async Task InsertManyAsync(IReadOnlyCollection<TelemetryDocument> telemetryPoints, CancellationToken cancellationToken = default)
    {
        if (telemetryPoints.Count == 0)
        {
            return;
        }

        await _telemetryCollection.InsertManyAsync(telemetryPoints, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyCollection<TelemetryDocument>> GetRecentByVehicleIdAsync(string vehicleId, int count, CancellationToken cancellationToken = default)
    {
        return await _telemetryCollection
            .Find(item => item.VehicleId == vehicleId)
            .SortByDescending(item => item.TimestampUtc)
            .Limit(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<TelemetryDocument?> GetLatestByVehicleIdAsync(string vehicleId, CancellationToken cancellationToken = default)
    {
        return await _telemetryCollection
            .Find(item => item.VehicleId == vehicleId)
            .SortByDescending(item => item.TimestampUtc)
            .Limit(1)
            .FirstOrDefaultAsync(cancellationToken);
    }
}

public sealed class PulseDiagnosticRepository : IPulseDiagnosticRepository
{
    private readonly IMongoCollection<SensorDiagnosticDocument> _diagnosticsCollection;

    public PulseDiagnosticRepository(IMongoDatabase database, IOptions<MongoSettings> mongoSettings)
    {
        var settings = mongoSettings.Value;
        _diagnosticsCollection = database.GetCollection<SensorDiagnosticDocument>(settings.DiagnosticsCollection);

        _diagnosticsCollection.Indexes.CreateMany(new[]
        {
            new CreateIndexModel<SensorDiagnosticDocument>(Builders<SensorDiagnosticDocument>.IndexKeys.Ascending(x => x.VehicleId)),
            new CreateIndexModel<SensorDiagnosticDocument>(Builders<SensorDiagnosticDocument>.IndexKeys.Descending(x => x.TimestampUtc))
        });
    }

    public async Task InsertManyAsync(IReadOnlyCollection<SensorDiagnosticDocument> diagnostics, CancellationToken cancellationToken = default)
    {
        if (diagnostics.Count == 0)
        {
            return;
        }

        await _diagnosticsCollection.InsertManyAsync(diagnostics, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyCollection<SensorDiagnosticDocument>> GetRecentByVehicleIdAsync(string vehicleId, int count, CancellationToken cancellationToken = default)
    {
        return await _diagnosticsCollection
            .Find(item => item.VehicleId == vehicleId)
            .SortByDescending(item => item.TimestampUtc)
            .Limit(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<SensorDiagnosticDocument?> GetLatestByVehicleIdAsync(string vehicleId, CancellationToken cancellationToken = default)
    {
        return await _diagnosticsCollection
            .Find(item => item.VehicleId == vehicleId)
            .SortByDescending(item => item.TimestampUtc)
            .Limit(1)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
