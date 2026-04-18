#nullable enable

namespace NovaDrive.Api.Services;

public sealed class PulseGrpcService(
    ILogger<PulseGrpcService> logger,
    IPulseTelemetryRepository telemetryRepository,
    IPulseDiagnosticRepository diagnosticRepository,
    IHubContext<PulseHub> pulseHubContext) : PulseIngestion.PulseIngestionBase
{
    public override async Task<IngestionSummary> StreamTelemetry(IAsyncStreamReader<TelemetryPoint> requestStream, ServerCallContext context)
    {
        var telemetryBatch = new List<TelemetryDocument>();
        var failed = 0;

        await foreach (var point in requestStream.ReadAllAsync(context.CancellationToken))
        {
            if (!TryMapTelemetry(point, out var telemetryDocument))
            {
                failed++;
                logger.LogWarning("Rejected telemetry point for vehicle {VehicleId}", point.VehicleId);
                continue;
            }

            telemetryBatch.Add(telemetryDocument!);
        }

        await telemetryRepository.InsertManyAsync(telemetryBatch, context.CancellationToken);

        foreach (var telemetry in telemetryBatch)
        {
            await pulseHubContext.Clients.All.SendAsync("TelemetryReceived", new
            {
                telemetry.VehicleId,
                telemetry.TimestampUtc,
                telemetry.Latitude,
                telemetry.Longitude,
                telemetry.SpeedKph,
                telemetry.BatteryPercentage,
                telemetry.HardwareTemperatureCelsius
            }, context.CancellationToken);
        }

        return new IngestionSummary
        {
            ProcessedCount = telemetryBatch.Count,
            FailedCount = failed,
            StatusMessage = $"Processed {telemetryBatch.Count} telemetry records."
        };
    }

    public override async Task<IngestionSummary> StreamDiagnostics(IAsyncStreamReader<SensorDiagnosticLog> requestStream, ServerCallContext context)
    {
        var diagnosticsBatch = new List<SensorDiagnosticDocument>();
        var failed = 0;

        await foreach (var diagnostic in requestStream.ReadAllAsync(context.CancellationToken))
        {
            if (!TryMapDiagnostic(diagnostic, out var mappedDiagnostic))
            {
                failed++;
                logger.LogWarning("Rejected diagnostic log for vehicle {VehicleId}", diagnostic.VehicleId);
                continue;
            }

            diagnosticsBatch.Add(mappedDiagnostic!);
        }

        await diagnosticRepository.InsertManyAsync(diagnosticsBatch, context.CancellationToken);

        foreach (var diagnostic in diagnosticsBatch)
        {
            await pulseHubContext.Clients.All.SendAsync("DiagnosticReceived", new
            {
                diagnostic.VehicleId,
                diagnostic.TimestampUtc,
                SensorType = diagnostic.SensorType.ToString(),
                diagnostic.ErrorCode,
                Severity = diagnostic.Severity.ToString(),
                RawDataJson = diagnostic.RawData.ToJson()
            }, context.CancellationToken);
        }

        return new IngestionSummary
        {
            ProcessedCount = diagnosticsBatch.Count,
            FailedCount = failed,
            StatusMessage = $"Processed {diagnosticsBatch.Count} diagnostics records."
        };
    }

    private static bool TryMapTelemetry(TelemetryPoint point, out TelemetryDocument? telemetry)
    {
        telemetry = null;

        if (string.IsNullOrWhiteSpace(point.VehicleId))
        {
            return false;
        }

        if (point.Latitude is < -90 or > 90 || point.Longitude is < -180 or > 180)
        {
            return false;
        }

        if (point.BatteryPercentage is < 0 or > 100)
        {
            return false;
        }

        if (point.SpeedKph < 0)
        {
            return false;
        }

        if (point.TimestampUnixMs <= 0)
        {
            return false;
        }

        var timestamp = DateTimeOffset.FromUnixTimeMilliseconds(point.TimestampUnixMs).UtcDateTime;

        telemetry = new TelemetryDocument
        {
            VehicleId = point.VehicleId,
            TimestampUtc = timestamp,
            Latitude = point.Latitude,
            Longitude = point.Longitude,
            SpeedKph = point.SpeedKph,
            BatteryPercentage = point.BatteryPercentage,
            HardwareTemperatureCelsius = point.HardwareTemperatureCelsius
        };

        return true;
    }

    private static bool TryMapDiagnostic(SensorDiagnosticLog diagnostic, out SensorDiagnosticDocument? mappedDiagnostic)
    {
        mappedDiagnostic = null;

        if (string.IsNullOrWhiteSpace(diagnostic.VehicleId) || string.IsNullOrWhiteSpace(diagnostic.ErrorCode))
        {
            return false;
        }

        if (diagnostic.TimestampUnixMs <= 0)
        {
            return false;
        }

        if (!TryMapSensorType(diagnostic.SensorType, out var sensorType))
        {
            return false;
        }

        if (!TryMapSeverity(diagnostic.Severity, out var severity))
        {
            return false;
        }

        if (!TryParseRawData(diagnostic.RawDataJson, out var rawData))
        {
            return false;
        }

        mappedDiagnostic = new SensorDiagnosticDocument
        {
            VehicleId = diagnostic.VehicleId,
            TimestampUtc = DateTimeOffset.FromUnixTimeMilliseconds(diagnostic.TimestampUnixMs).UtcDateTime,
            SensorType = sensorType,
            ErrorCode = diagnostic.ErrorCode,
            Severity = severity,
            RawData = rawData
        };

        return true;
    }

    private static bool TryParseRawData(string rawDataJson, out BsonDocument rawData)
    {
        rawData = new BsonDocument();

        if (string.IsNullOrWhiteSpace(rawDataJson))
        {
            return false;
        }

        try
        {
            rawData = BsonDocument.Parse(rawDataJson);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryMapSensorType(SensorType sensorType, out PulseSensorType mappedSensorType)
    {
        mappedSensorType = sensorType switch
        {
            SensorType.Lidar => PulseSensorType.Lidar,
            SensorType.Radar => PulseSensorType.Radar,
            SensorType.Camera => PulseSensorType.Camera,
            _ => default
        };

        return sensorType is SensorType.Lidar or SensorType.Radar or SensorType.Camera;
    }

    private static bool TryMapSeverity(DiagnosticSeverity severity, out PulseDiagnosticSeverity mappedSeverity)
    {
        mappedSeverity = severity switch
        {
            DiagnosticSeverity.Info => PulseDiagnosticSeverity.Info,
            DiagnosticSeverity.Warning => PulseDiagnosticSeverity.Warning,
            DiagnosticSeverity.Critical => PulseDiagnosticSeverity.Critical,
            _ => default
        };

        return severity is DiagnosticSeverity.Info or DiagnosticSeverity.Warning or DiagnosticSeverity.Critical;
    }
}
