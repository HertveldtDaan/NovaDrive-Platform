using System.Text.Json;

var grpcUrl = Environment.GetEnvironmentVariable("PULSE_GRPC_URL") ?? "http://localhost:50051";
var hubUrl = Environment.GetEnvironmentVariable("PULSE_HUB_URL") ?? "http://localhost:5147/pulse-hub";
var apiUrl = Environment.GetEnvironmentVariable("PULSE_API_URL") ?? "http://localhost:5147";
var configuredVehicleIds = GetConfiguredVehicleIds();

Console.WriteLine("Pulse Simulator started.");
Console.WriteLine($"gRPC target: {grpcUrl}");
Console.WriteLine($"Hub target:  {hubUrl}");
Console.WriteLine($"API target:  {apiUrl}");
Console.WriteLine("Vehicle source: active vehicles from API (/vehicles/active-ids).");

using var grpcChannel = GrpcChannel.ForAddress(grpcUrl);
var pulseClient = new PulseIngestion.PulseIngestionClient(grpcChannel);

var running = true;
while (running)
{
    Console.WriteLine();
    Console.WriteLine("==== Pulse Simulator Menu ====");
    Console.WriteLine("1. Simulate 1 vehicle (30 points)");
    Console.WriteLine("2. Simulate fleet (5 vehicles, 60 points)");
    Console.WriteLine("3. Burst simulation (10 vehicles, 120 points)");
    Console.WriteLine("4. Listen to Pulse hub events");
    Console.WriteLine("Q. Quit");
    Console.Write("Select an option: ");

    var input = Console.ReadLine()?.Trim().ToUpperInvariant();

    switch (input)
    {
        case "1":
            await RunFleetSimulationAsync(pulseClient, apiUrl, vehicleCount: 1, pointsPerVehicle: 30, intervalMs: 1000, diagnosticChance: 0.08, configuredVehicleIds);
            break;
        case "2":
            await RunFleetSimulationAsync(pulseClient, apiUrl, vehicleCount: 5, pointsPerVehicle: 60, intervalMs: 1000, diagnosticChance: 0.12, configuredVehicleIds);
            break;
        case "3":
            await RunFleetSimulationAsync(pulseClient, apiUrl, vehicleCount: 10, pointsPerVehicle: 120, intervalMs: 250, diagnosticChance: 0.2, configuredVehicleIds);
            break;
        case "4":
            await ListenToPulseHubAsync(hubUrl);
            break;
        case "Q":
            running = false;
            break;
        default:
            Console.WriteLine("Unknown option.");
            break;
    }
}

Console.WriteLine("Pulse Simulator stopped.");

static async Task RunFleetSimulationAsync(
    PulseIngestion.PulseIngestionClient pulseClient,
    string apiUrl,
    int vehicleCount,
    int pointsPerVehicle,
    int intervalMs,
    double diagnosticChance,
    IReadOnlyList<string> configuredVehicleIds)
{
    var discoveredVehicleIds = await GetActiveVehicleIdsFromApiAsync(apiUrl);

    IReadOnlyList<string> vehicleIds = discoveredVehicleIds.Count > 0
        ? discoveredVehicleIds.Take(vehicleCount).ToList()
        : configuredVehicleIds.Take(vehicleCount).ToList();

    Console.WriteLine();
    Console.WriteLine($"Starting simulation for up to {vehicleCount} vehicle(s)...");

    if (vehicleIds.Count == 0)
    {
        Console.WriteLine("No active vehicles found via API, and no fallback vehicle IDs configured.");
        Console.WriteLine("Ensure there are vehicles with IsActive=true, or set PULSE_VEHICLE_IDS as fallback.");
        return;
    }

    if (discoveredVehicleIds.Count > 0)
    {
        Console.WriteLine($"Using active vehicle IDs from API: {string.Join(", ", vehicleIds)}");
    }
    else
    {
        Console.WriteLine($"Falling back to configured vehicle IDs: {string.Join(", ", vehicleIds)}");
    }

    var tasks = vehicleIds
        .Select(vehicleId => StreamVehicleDataAsync(
            pulseClient,
            vehicleId,
            pointsPerVehicle,
            intervalMs,
            diagnosticChance));

    await Task.WhenAll(tasks);
    Console.WriteLine("Simulation complete.");
}

static async Task<IReadOnlyList<string>> GetActiveVehicleIdsFromApiAsync(string apiUrl)
{
    try
    {
        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri(apiUrl)
        };

        var response = await httpClient.GetFromJsonAsync<List<int>>("/vehicles/active-ids");
        if (response == null || response.Count == 0)
        {
            return Array.Empty<string>();
        }

        return response
            .Select(id => id.ToString())
            .ToList();
    }
    catch
    {
        return Array.Empty<string>();
    }
}

static IReadOnlyList<string> GetConfiguredVehicleIds()
{
    var rawVehicleIds = Environment.GetEnvironmentVariable("PULSE_VEHICLE_IDS");
    if (string.IsNullOrWhiteSpace(rawVehicleIds))
    {
        return Array.Empty<string>();
    }

    return rawVehicleIds
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

static async Task StreamVehicleDataAsync(
    PulseIngestion.PulseIngestionClient pulseClient,
    string vehicleId,
    int pointsCount,
    int intervalMs,
    double diagnosticChance)
{
    var random = new Random(HashCode.Combine(vehicleId, Environment.TickCount));
    var state = VehicleSimulationState.Create(vehicleId, random);

    using var telemetryCall = pulseClient.StreamTelemetry();
    using var diagnosticCall = pulseClient.StreamDiagnostics();

    var diagnosticsSent = 0;

    for (var index = 0; index < pointsCount; index++)
    {
        state.Advance(random);
        var timestampUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + index;

        await telemetryCall.RequestStream.WriteAsync(new TelemetryPoint
        {
            VehicleId = vehicleId,
            TimestampUnixMs = timestampUnixMs,
            Latitude = state.Latitude,
            Longitude = state.Longitude,
            SpeedKph = state.SpeedKph,
            BatteryPercentage = state.BatteryPercentage,
            HardwareTemperatureCelsius = state.HardwareTemperatureCelsius
        });

        if (random.NextDouble() < diagnosticChance)
        {
            var diagnostic = BuildDiagnosticLog(vehicleId, state, random, timestampUnixMs);
            await diagnosticCall.RequestStream.WriteAsync(diagnostic);
            diagnosticsSent++;
        }

        await Task.Delay(intervalMs);
    }

    await telemetryCall.RequestStream.CompleteAsync();
    await diagnosticCall.RequestStream.CompleteAsync();

    var telemetrySummary = await telemetryCall;
    var diagnosticSummary = await diagnosticCall;

    Console.WriteLine($"[{vehicleId}] Telemetry processed: {telemetrySummary.ProcessedCount}, failed: {telemetrySummary.FailedCount}");
    Console.WriteLine($"[{vehicleId}] Diagnostics sent: {diagnosticsSent}, processed: {diagnosticSummary.ProcessedCount}, failed: {diagnosticSummary.FailedCount}");
}

static SensorDiagnosticLog BuildDiagnosticLog(string vehicleId, VehicleSimulationState state, Random random, long timestampUnixMs)
{
    var sensorType = random.Next(0, 3) switch
    {
        0 => SensorType.Lidar,
        1 => SensorType.Radar,
        _ => SensorType.Camera
    };

    var severity = random.Next(0, 3) switch
    {
        0 => DiagnosticSeverity.Info,
        1 => DiagnosticSeverity.Warning,
        _ => DiagnosticSeverity.Critical
    };

    var rawDataJson = JsonSerializer.Serialize(new
    {
        sample = random.Next(1000, 9999),
        distance = Math.Round(random.NextDouble() * 120, 2),
        confidence = Math.Round(random.NextDouble(), 3),
        speed = Math.Round(state.SpeedKph, 2),
        battery = Math.Round(state.BatteryPercentage, 2)
    });

    var sensorCode = sensorType switch
    {
        SensorType.Lidar => "LID",
        SensorType.Radar => "RAD",
        SensorType.Camera => "CAM",
        _ => "UNK"
    };

    var severityCode = severity switch
    {
        DiagnosticSeverity.Info => "I",
        DiagnosticSeverity.Warning => "W",
        DiagnosticSeverity.Critical => "C",
        _ => "U"
    };

    return new SensorDiagnosticLog
    {
        VehicleId = vehicleId,
        TimestampUnixMs = timestampUnixMs,
        SensorType = sensorType,
        Severity = severity,
        ErrorCode = $"{sensorCode}-{severityCode}-{random.Next(100, 999)}",
        RawDataJson = rawDataJson
    };
}

static async Task ListenToPulseHubAsync(string hubUrl)
{
    await using var connection = new HubConnectionBuilder()
        .WithUrl(hubUrl)
        .WithAutomaticReconnect()
        .Build();

    connection.On<object>("TelemetryReceived", payload =>
    {
        Console.WriteLine($"[Hub Telemetry] {JsonSerializer.Serialize(payload)}");
    });

    connection.On<object>("DiagnosticReceived", payload =>
    {
        Console.WriteLine($"[Hub Diagnostic] {JsonSerializer.Serialize(payload)}");
    });

    await connection.StartAsync();

    Console.WriteLine();
    Console.WriteLine("Listening to pulse hub events. Press ENTER to stop.");
    Console.ReadLine();

    await connection.StopAsync();
}

file sealed class VehicleSimulationState
{
    public required string VehicleId { get; init; }
    public required double Latitude { get; set; }
    public required double Longitude { get; set; }
    public required double SpeedKph { get; set; }
    public required double BatteryPercentage { get; set; }
    public required double HardwareTemperatureCelsius { get; set; }

    public static VehicleSimulationState Create(string vehicleId, Random random)
    {
        return new VehicleSimulationState
        {
            VehicleId = vehicleId,
            Latitude = 50.85 + random.NextDouble() * 0.02,
            Longitude = 4.35 + random.NextDouble() * 0.02,
            SpeedKph = 10 + random.NextDouble() * 40,
            BatteryPercentage = 60 + random.NextDouble() * 40,
            HardwareTemperatureCelsius = 35 + random.NextDouble() * 10
        };
    }

    public void Advance(Random random)
    {
        Latitude = Math.Clamp(Latitude + (random.NextDouble() - 0.5) * 0.0015, -90, 90);
        Longitude = Math.Clamp(Longitude + (random.NextDouble() - 0.5) * 0.0015, -180, 180);
        SpeedKph = Math.Clamp(SpeedKph + (random.NextDouble() - 0.5) * 6, 0, 130);
        BatteryPercentage = Math.Clamp(BatteryPercentage - random.NextDouble() * 0.12, 0, 100);
        HardwareTemperatureCelsius = Math.Clamp(HardwareTemperatureCelsius + (random.NextDouble() - 0.5) * 1.2, -20, 120);
    }
}
