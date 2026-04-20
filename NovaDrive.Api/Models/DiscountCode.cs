namespace NovaDrive.Api.Models;

public enum DiscountType
{
    Percentage,
    Flat
}

public class DiscountCode
{
    public int Id { get; set; }
    public string Code { get; set; }
    public DiscountType Type { get; set; }
    public decimal Value { get; set; }
    public DateTime ExpiryDate { get; set; }
    public decimal MinimumRideValue { get; set; }
    public bool Active { get; set; }

    public ICollection<DiscountCodeUsage> Usages { get; set; } = new List<DiscountCodeUsage>();
}

public class DiscountCodeUsage
{
    public int Id { get; set; }
    public int DiscountCodeId { get; set; }
    public DiscountCode DiscountCode { get; set; }
    public int PassengerId { get; set; }
    public Passenger Passenger { get; set; }
    public int RideId { get; set; }
    public Ride Ride { get; set; }
    public DateTime UsedAt { get; set; }
}
