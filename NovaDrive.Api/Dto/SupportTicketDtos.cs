#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class SupportTicketInputRequest
{
    public int PassengerId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SupportTicketPriority Priority { get; set; }
    public SupportTicketStatus Status { get; set; }
}

public sealed class SupportTicketResponse
{
    public int Id { get; set; }
    public int PassengerId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SupportTicketPriority Priority { get; set; }
    public SupportTicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public SupportTicketPassengerResponse? Passenger { get; set; }
}

public sealed class SupportTicketPassengerResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
}