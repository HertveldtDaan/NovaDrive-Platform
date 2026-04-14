namespace NovaDrive.Api.Models;

public enum SupportTicketPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum SupportTicketStatus
{
    Open,
    InProgress,
    Resolved
}

public class SupportTicket
{
    public int Id { get; set; }

    public int PassengerId { get; set; }
    public Passenger Passenger { get; set; }

    public string Subject { get; set; }
    public string Description { get; set; }
    public SupportTicketPriority Priority { get; set; }
    public SupportTicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}