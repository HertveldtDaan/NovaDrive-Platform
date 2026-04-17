namespace NovaDrive.Api.Repositories;

public interface IMaintenanceRepository
{
    Task<ICollection<Maintenance>> GetAllMaintenances();
    Task<Maintenance> GetMaintenanceById(int id);
    Task AddMaintenance(Maintenance maintenance);
    Task DeleteMaintenance(int id);
}

public class MaintenanceRepository(NovaDriveDbContext _context) : IMaintenanceRepository
{
    public async Task<ICollection<Maintenance>> GetAllMaintenances()
    {
        return await _context.Maintenances
            .AsNoTracking()
            .Include(m => m.Vehicle)
            .OrderByDescending(m => m.ServiceDate)
            .ToListAsync();
    }

    public async Task<Maintenance> GetMaintenanceById(int id)
    {
        return await _context.Maintenances
            .Include(m => m.Vehicle)
            .FirstOrDefaultAsync(m => m.Id == id);

    }

    public async Task AddMaintenance(Maintenance maintenance)
    {
        var vehicle = await _context.Vehicles.FindAsync(maintenance.VehicleId);
        if (vehicle == null)        {
            throw new KeyNotFoundException($"Vehicle with id {maintenance.VehicleId} was not found.");
        }
        _context.Maintenances.Add(maintenance);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteMaintenance(int id)
    {
        var maintenance = await _context.Maintenances.FindAsync(id);

        _context.Maintenances.Remove(maintenance);
        await _context.SaveChangesAsync();
    }
}