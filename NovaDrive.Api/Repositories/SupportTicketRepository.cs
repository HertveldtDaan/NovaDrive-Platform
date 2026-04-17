namespace NovaDrive.Api.Repositories;

public interface ISupportTicketRepository
{
    Task<ICollection<SupportTicket>> GetAllSupportTickets();
    Task<SupportTicket> GetSupportTicketById(int id);
    Task AddSupportTicket(SupportTicket supportTicket);
    Task UpdateSupportTicketPriority(int id, SupportTicketPriority priority);
    Task UpdateSupportTicketStatus(int id, SupportTicketStatus status);
    Task DeleteSupportTicket(int id);
}

public class SupportTicketRepository(NovaDriveDbContext _context) : ISupportTicketRepository
{
    public async Task<ICollection<SupportTicket>> GetAllSupportTickets()
    {
        return await _context.SupportTickets
            .AsNoTracking()
            .Include(st => st.Passenger)
            .OrderByDescending(st => st.CreatedAt)
            .ToListAsync();
    }

    public async Task<SupportTicket> GetSupportTicketById(int id)
    {
        return await _context.SupportTickets
            .Include(st => st.Passenger)
            .FirstOrDefaultAsync(st => st.Id == id);
    }

    public async Task AddSupportTicket(SupportTicket supportTicket)
    {
        var passenger = await _context.Passengers.FindAsync(supportTicket.PassengerId);
        if (passenger == null)
        {
            throw new KeyNotFoundException($"Passenger with id {supportTicket.PassengerId} was not found.");
        }

        _context.SupportTickets.Add(supportTicket);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateSupportTicketPriority(int id, SupportTicketPriority priority)
    {
        var supportTicket = await _context.SupportTickets.FindAsync(id);
        if (supportTicket != null)
        {
            supportTicket.Priority = priority;
            await _context.SaveChangesAsync();
        }
    }

    public async Task UpdateSupportTicketStatus(int id, SupportTicketStatus status)
    {
        var supportTicket = await _context.SupportTickets.FindAsync(id);
        if (supportTicket != null)
        {
            supportTicket.Status = status;
            await _context.SaveChangesAsync();
        }
    }

    public async Task DeleteSupportTicket(int id)
    {
        var supportTicket = await _context.SupportTickets.FindAsync(id);
        if (supportTicket != null)
        {
            _context.SupportTickets.Remove(supportTicket);
            await _context.SaveChangesAsync();
        }
    }
}