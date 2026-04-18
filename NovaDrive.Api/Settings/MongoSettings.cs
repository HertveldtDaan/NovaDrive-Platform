namespace NovaDrive.Api.Settings;

public sealed class MongoSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27018";
    public string DatabaseName { get; set; } = "novadrive_pulse";
    public string TelemetryCollection { get; set; } = "telemetry";
    public string DiagnosticsCollection { get; set; } = "diagnostics";
}
