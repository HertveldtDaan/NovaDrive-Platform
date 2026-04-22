#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IUserRepository
{
    Task<ICollection<User>> GetAllUsers();
    Task<User?> GetUserById(int id);
    Task<User?> GetUserForUpdate(int id);
    Task<Passenger?> GetPassengerByUserId(int userId);
    Task<Vehicle?> GetVehicleByUserId(int userId);
    Task AddUser(User user);
    Task UpdateUser(User user);
    Task AddPassenger(Passenger passenger);
    Task AddVehicle(Vehicle vehicle);
    Task RemovePassenger(Passenger passenger);
    Task RemoveVehicle(Vehicle vehicle);
    Task RemoveUser(User user);
    Task DeductPassengerPointsAsync(int passengerId, int points);
    Task<ICollection<int>> GetActiveVehicleIds();
}

public class UserRepository(NovaDriveDbContext _context) : IUserRepository
{
    public async Task<ICollection<User>> GetAllUsers()
    {
        return await _context.Set<User>()
            .AsNoTracking()
            .Include(u => u.PassengerProfile)
            .Include(u => u.VehicleProfile)
            .OrderBy(u => u.Id)
            .ToListAsync();
    }

    public async Task<User?> GetUserById(int id)
    {
        return await _context.Set<User>()
            .AsNoTracking()
            .Include(u => u.PassengerProfile)
            .Include(u => u.VehicleProfile)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<User?> GetUserForUpdate(int id)
    {
        return await _context.Set<User>().FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<Passenger?> GetPassengerByUserId(int userId)
    {
        return await _context.Passengers.FirstOrDefaultAsync(passenger => passenger.UserId == userId);
    }

    public async Task<Vehicle?> GetVehicleByUserId(int userId)
    {
        return await _context.Vehicles.FirstOrDefaultAsync(vehicle => vehicle.UserId == userId);
    }

    public async Task AddUser(User user)
    {
        _context.Set<User>().Add(user);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateUser(User user)
    {
        _context.Set<User>().Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task AddPassenger(Passenger passenger)
    {
        _context.Passengers.Add(passenger);
        await _context.SaveChangesAsync();
    }

    public async Task AddVehicle(Vehicle vehicle)
    {
        _context.Vehicles.Add(vehicle);
        await _context.SaveChangesAsync();
    }

    public async Task RemovePassenger(Passenger passenger)
    {
        _context.Passengers.Remove(passenger);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveVehicle(Vehicle vehicle)
    {
        _context.Vehicles.Remove(vehicle);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveUser(User user)
    {
        _context.Set<User>().Remove(user);
        await _context.SaveChangesAsync();
    }

    public async Task DeductPassengerPointsAsync(int passengerId, int points)
    {
        var passenger = await _context.Passengers.FirstOrDefaultAsync(p => p.Id == passengerId);
        if (passenger != null && passenger.Points >= points)
        {
            passenger.Points -= points;
            _context.Passengers.Update(passenger);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<ICollection<int>> GetActiveVehicleIds()
    {
        return await _context.Vehicles
            .AsNoTracking()
            .Where(vehicle => vehicle.IsActive)
            .OrderBy(vehicle => vehicle.Id)
            .Select(vehicle => vehicle.Id)
            .ToListAsync();
    }
}