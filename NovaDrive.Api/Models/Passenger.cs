#nullable enable

namespace NovaDrive.Api.Models;

public class Passenger
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string FullName { get; set; }
    public string HomeAddress { get; set; }
    public int Points { get; set; }
    public string PreferredPaymentMethod { get; set; }

    public ICollection<Ride> Rides { get; set; } = new List<Ride>();
    public ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}