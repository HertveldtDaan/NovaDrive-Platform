#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IUserRepository
{
    Task<ICollection<User>> GetAllUsers();
    Task<User?> GetUserById(int id);
    Task<User?> GetUserByEmail(string email);
    Task<User?> GetUserForUpdate(int id);
    Task<Passenger?> GetPassengerByUserId(int userId);
    Task<Vehicle?> GetVehicleByUserId(int userId);
    Task<Vehicle?> GetVehicleById(int id);
    Task<Vehicle?> GetVehicleByIdForUpdate(int id);
    Task<Vehicle?> GetVehicleByVin(string vin);
    Task<Vehicle?> GetVehicleByLicensePlate(string licensePlate);
    Task<ICollection<Vehicle>> GetAllVehicles();
    Task AddUser(User user);
    Task UpdateUser(User user);
    Task AddPassenger(Passenger passenger);
    Task AddVehicle(Vehicle vehicle);
    Task UpdateVehicle(Vehicle vehicle);
    Task RemovePassenger(Passenger passenger);
    Task RemoveVehicle(Vehicle vehicle);
    Task RemoveUser(User user);
    Task RemoveVehicleWithUser(Vehicle vehicle);
    Task DeductPassengerPoints(int passengerId, int points);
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
    public async Task<User?> GetUserByEmail(string email)
    {
        return await _context.Set<User>()
            .FirstOrDefaultAsync(u => u.Email == email);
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

    public async Task<Vehicle?> GetVehicleById(int id)
    {
        return await _context.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Vehicle?> GetVehicleByIdForUpdate(int id)
    {
        return await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<Vehicle?> GetVehicleByVin(string vin)
    {
        return await _context.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Vin == vin);
    }

    public async Task<Vehicle?> GetVehicleByLicensePlate(string licensePlate)
    {
        return await _context.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.LicensePlate == licensePlate);
    }

    public async Task<ICollection<Vehicle>> GetAllVehicles()
    {
        return await _context.Vehicles.AsNoTracking().OrderBy(v => v.Model).ToListAsync();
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

    public async Task UpdateVehicle(Vehicle vehicle)
    {
        _context.Vehicles.Update(vehicle);
        await _context.SaveChangesAsync();
    }

    public async Task RemovePassenger(Passenger passenger)
    {
        // Delete Rides that reference this passenger
        var rides = await _context.Rides
            .Where(r => r.PassengerId == passenger.Id)
            .ToListAsync();
        _context.Rides.RemoveRange(rides);

        // Delete SupportTickets that reference this passenger
        var supportTickets = await _context.SupportTickets
            .Where(st => st.PassengerId == passenger.Id)
            .ToListAsync();
        _context.SupportTickets.RemoveRange(supportTickets);

        // Remove the passenger
        _context.Passengers.Remove(passenger);

        // Save all deletions in a single transaction
        await _context.SaveChangesAsync();
    }

    public async Task RemoveVehicle(Vehicle vehicle)
    {
        _context.Vehicles.Remove(vehicle);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveVehicleWithUser(Vehicle vehicle)
    {
        // Delete DiscountCodeUsages that reference the rides
        var rides = await _context.Rides.Where(r => r.VehicleId == vehicle.Id).ToListAsync();
        var rideIds = rides.Select(r => r.Id).ToList();

        if (rideIds.Any())
        {
            var discountCodeUsages = await _context.DiscountCodeUsages
                .Where(d => rideIds.Contains(d.RideId))
                .ToListAsync();
            _context.DiscountCodeUsages.RemoveRange(discountCodeUsages);
        }

        // Remove all rides associated with this vehicle
        _context.Rides.RemoveRange(rides);

        // Remove the associated user if it exists
        if (vehicle.UserId.HasValue)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == vehicle.UserId.Value);
            if (user != null)
            {
                _context.Users.Remove(user);
            }
        }

        // Remove the vehicle
        _context.Vehicles.Remove(vehicle);

        // Save all deletions in a single transaction
        await _context.SaveChangesAsync();
    }

    public async Task RemoveUser(User user)
    {
        _context.Set<User>().Remove(user);
        await _context.SaveChangesAsync();
    }

    public async Task DeductPassengerPoints(int passengerId, int points)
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