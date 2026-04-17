#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IRideRepository
{
    Task<ICollection<Ride>> GetAllRides();
    Task<Ride?> GetRideById(int id);
    Task AddRide(Ride ride);
    Task UpdateRide(Ride ride);
    Task<Passenger?> GetPassengerById(int passengerId);
    Task<Vehicle?> GetVehicleById(int vehicleId);
    Task<Vehicle?> GetClosestAvailableVehicle(string pickupLocation);
}

public sealed class RideRepository(NovaDriveDbContext _context) : IRideRepository
{
    public async Task<ICollection<Ride>> GetAllRides()
    {
        return await _context.Rides
            .AsNoTracking()
            .Include(ride => ride.Payment)
            .OrderByDescending(ride => ride.RequestedAt)
            .ToListAsync();
    }

    public async Task<Ride?> GetRideById(int id)
    {
        return await _context.Rides
            .Include(ride => ride.Passenger)
                .ThenInclude(passenger => passenger.User)
            .Include(ride => ride.Vehicle)
            .Include(ride => ride.Payment)
            .FirstOrDefaultAsync(ride => ride.Id == id);
    }

    public async Task AddRide(Ride ride)
    {
        _context.Rides.Add(ride);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateRide(Ride ride)
    {
        _context.Rides.Update(ride);
        await _context.SaveChangesAsync();
    }

    public async Task<Passenger?> GetPassengerById(int passengerId)
    {
        return await _context.Passengers
            .Include(passenger => passenger.User)
            .FirstOrDefaultAsync(passenger => passenger.Id == passengerId);
    }

    public async Task<Vehicle?> GetVehicleById(int vehicleId)
    {
        return await _context.Vehicles.FirstOrDefaultAsync(vehicle => vehicle.Id == vehicleId);
    }

    public async Task<Vehicle?> GetClosestAvailableVehicle(string pickupLocation)
    {
        // Current schema has no GPS coordinates, so we pick the first active vehicle.
        return await _context.Vehicles
            .AsNoTracking()
            .Where(vehicle => vehicle.IsActive)
            .OrderBy(vehicle => vehicle.Id)
            .FirstOrDefaultAsync();
    }
}
