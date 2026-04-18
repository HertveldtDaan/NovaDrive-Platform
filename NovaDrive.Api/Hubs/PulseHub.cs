namespace NovaDrive.Api.Hubs;

public sealed class PulseHub : Hub
{
    public Task<string> Ping() => Task.FromResult("PulseHub alive");
}
