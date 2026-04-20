#nullable enable

namespace NovaDrive.Api.Dto;

public sealed class DiscountCodeInputRequest
{
    public string Code { get; set; } = string.Empty;
    public DiscountType Type { get; set; }
    public decimal Value { get; set; }
    public DateTime ExpiryDate { get; set; }
    public decimal MinimumRideValue { get; set; }
    public bool Active { get; set; }
}

public sealed class DiscountCodeResponse
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public DiscountType Type { get; set; }
    public decimal Value { get; set; }
    public DateTime ExpiryDate { get; set; }
    public decimal MinimumRideValue { get; set; }
    public bool Active { get; set; }
}
