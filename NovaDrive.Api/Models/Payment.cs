#nullable enable

namespace NovaDrive.Api.Models;

public enum PaymentCurrency
{
    EUR,
    USD
}

public enum PaymentStatus
{
    Pending,
    Succeeded,
    Failed
}

public class Payment
{
    public int Id { get; set; }

    public int RideId { get; set; }
    public Ride Ride { get; set; }

    public decimal Amount { get; set; }
    public PaymentCurrency Currency { get; set; }
    public PaymentStatus Status { get; set; }
    public string? BankTransactionReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? AppliedDiscountCode { get; set; }
    // public DateTime ReceiptEmailSentAt { get; set; }
}