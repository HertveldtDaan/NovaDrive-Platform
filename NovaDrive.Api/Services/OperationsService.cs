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

    // ---------------------- Discount code methods -----------------------
    Task<ICollection<DiscountCode>> GetAllDiscountCodes();
    Task<bool> DiscountCodeExists(string code);
    Task AddDiscountCode(DiscountCode discountCode);
    Task<bool> DeleteDiscountCode(int id);
}

public class OperationsService(
    IMaintenanceRepository _maintenanceRepository,
    ISupportTicketRepository _supportTicketRepository,
    IDiscountCodeRepository _discountCodeRepository, // <-- Repository toegevoegd
    ILogger<OperationsService> _logger) : IOperationsService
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
        _logger.LogInformation(
            "Creating maintenance item for vehicle {VehicleId} with description {Description}.",
            maintenance.VehicleId,
            maintenance.Description);
        await _maintenanceRepository.AddMaintenance(maintenance);
    }

    public async Task DeleteMaintenance(int id)
    {
        _logger.LogInformation("Deleting maintenance item with id {MaintenanceId}.", id);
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
        _logger.LogInformation(
            "Creating support ticket for passenger {PassengerId} with priority {Priority}.",
            supportTicket.PassengerId,
            supportTicket.Priority);
        await _supportTicketRepository.AddSupportTicket(supportTicket);
    }

    public async Task UpdateSupportTicketPriority(int id, SupportTicketPriority priority)
    {
        _logger.LogInformation(
            "Updating support ticket {SupportTicketId} priority to {Priority}.",
            id,
            priority);
        await _supportTicketRepository.UpdateSupportTicketPriority(id, priority);
    }

    public async Task UpdateSupportTicketStatus(int id, SupportTicketStatus status)
    {
        _logger.LogInformation(
            "Updating support ticket {SupportTicketId} status to {Status}.",
            id,
            status);
        await _supportTicketRepository.UpdateSupportTicketStatus(id, status);
    }

    public async Task DeleteSupportTicket(int id)
    {
        _logger.LogInformation("Deleting support ticket met id {SupportTicketId}.", id);
        await _supportTicketRepository.DeleteSupportTicket(id);
    }

    //--------------- Discount code methods -----------------------------------
    public async Task<ICollection<DiscountCode>> GetAllDiscountCodes()
    {
        return await _discountCodeRepository.GetAll();
    }

    public async Task<bool> DiscountCodeExists(string code)
    {
        return await _discountCodeRepository.CodeExists(code);
    }

    public async Task AddDiscountCode(DiscountCode discountCode)
    {
        _logger.LogInformation("Creating discount code {Code}.", discountCode.Code);
        await _discountCodeRepository.Add(discountCode);
    }

    public async Task<bool> DeleteDiscountCode(int id)
    {
        _logger.LogInformation("Deleting discount code with id {Id}.", id);
        return await _discountCodeRepository.Delete(id);
    }
}