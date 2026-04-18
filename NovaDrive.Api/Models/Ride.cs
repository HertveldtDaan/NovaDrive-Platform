namespace NovaDrive.Api.Models;

public enum RideStatus
{
    Requested,
    InProgress,
    Completed,
    Cancelled
}

public class Ride
{
    public int Id { get; set; }

    public int PassengerId { get; set; }
    public Passenger Passenger { get; set; }

    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; }

    public double PickupLocationLatitude { get; set; }
    public double PickupLocationLongitude { get; set; }
    public double DestinationLocationLatitude { get; set; }
    public double DestinationLocationLongitude { get; set; }
    public RideStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Payment Payment { get; set; }
}