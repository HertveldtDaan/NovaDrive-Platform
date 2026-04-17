namespace NovaDrive.Api.Services;

public interface IOperationsService
{
    // ------------ Maintenance methods -------------------------------
    Task<ICollection<Maintenance>> GetAllMaintenances();
    Task<Maintenance> GetMaintenanceById(int id);
    Task AddMaintenance(Maintenance maintenance);
    Task DeleteMaintenance(int id);

    // ---------------------- Support ticket methods ----------------------
    Task<ICollection<SupportTicket>> GetAllSupportTickets();
    Task<SupportTicket> GetSupportTicketById(int id);
    Task AddSupportTicket(SupportTicket supportTicket);
    Task UpdateSupportTicketPriority(int id, SupportTicketPriority priority);
    Task UpdateSupportTicketStatus(int id, SupportTicketStatus status);
    Task DeleteSupportTicket(int id);

}

public class OperationsService(IMaintenanceRepository _maintenanceRepository, ISupportTicketRepository _supportTicketRepository) : IOperationsService
{
    //--------------- Maintenance methods -----------------------------------

    public async Task<ICollection<Maintenance>> GetAllMaintenances()
    {
        return await _maintenanceRepository.GetAllMaintenances();
    }

    public async Task<Maintenance> GetMaintenanceById(int id)
    {
        return await _maintenanceRepository.GetMaintenanceById(id);
    }

    public async Task AddMaintenance(Maintenance maintenance)
    {
        await _maintenanceRepository.AddMaintenance(maintenance);
    }

    public async Task DeleteMaintenance(int id)
    {
        await _maintenanceRepository.DeleteMaintenance(id);
    }


    //--------------- Support ticket methods -----------------------------------
    public async Task<ICollection<SupportTicket>> GetAllSupportTickets()
    {
        return await _supportTicketRepository.GetAllSupportTickets();
    }

    public async Task<SupportTicket> GetSupportTicketById(int id)
    {
        return await _supportTicketRepository.GetSupportTicketById(id);
    }

    public async Task AddSupportTicket(SupportTicket supportTicket)
    {
        await _supportTicketRepository.AddSupportTicket(supportTicket);
    }

    public async Task UpdateSupportTicketPriority(int id, SupportTicketPriority priority)
    {
        await _supportTicketRepository.UpdateSupportTicketPriority(id, priority);
    }

    public async Task UpdateSupportTicketStatus(int id, SupportTicketStatus status)
    {
        await _supportTicketRepository.UpdateSupportTicketStatus(id, status);
    }

    public async Task DeleteSupportTicket(int id)
    {
        await _supportTicketRepository.DeleteSupportTicket(id);

    }
}