#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class TelemetryResponse
{
    public string Id { get; set; } = string.Empty;
    public string VehicleId { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double SpeedKph { get; set; }
    public double BatteryPercentage { get; set; }
    public double HardwareTemperatureCelsius { get; set; }
}

public sealed class SensorDiagnosticResponse
{
    public string Id { get; set; } = string.Empty;
    public string VehicleId { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public PulseSensorType SensorType { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public PulseDiagnosticSeverity Severity { get; set; }
    public string RawDataJson { get; set; } = "{}";
}

public sealed class PulseSnapshotResponse
{
    public string VehicleId { get; set; } = string.Empty;
    public TelemetryResponse? LatestTelemetry { get; set; }
    public SensorDiagnosticResponse? LatestDiagnostic { get; set; }
    public int RecentTelemetryCount { get; set; }
    public int RecentDiagnosticsCount { get; set; }
}
