#nullable enable

namespace NovaDrive.Api.Models;

public enum PulseSensorType
{
    Lidar,
    Radar,
    Camera
}

public enum PulseDiagnosticSeverity
{
    Info,
    Warning,
    Critical
}

public sealed class TelemetryDocument
{
    public ObjectId Id { get; set; }
    public string VehicleId { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double SpeedKph { get; set; }
    public double BatteryPercentage { get; set; }
    public double HardwareTemperatureCelsius { get; set; }
}

public sealed class SensorDiagnosticDocument
{
    public ObjectId Id { get; set; }
    public string VehicleId { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public PulseSensorType SensorType { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public PulseDiagnosticSeverity Severity { get; set; }
    public BsonDocument RawData { get; set; } = new();
}
