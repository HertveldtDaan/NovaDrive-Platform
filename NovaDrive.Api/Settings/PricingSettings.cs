namespace NovaDrive.Api.Settings;

public class PricingSettings
{
    public decimal StartFareEur { get; set; }
    public decimal PricePerKmEur { get; set; }
    public decimal PricePerMinuteEur { get; set; }
    public decimal NightSurchargePercentage { get; set; }
    public decimal VatPercentage { get; set; }
    public decimal MinimumFareEur { get; set; }
    public decimal EurToUsdRate { get; set; }
    public string BrusselsTimezoneName { get; set; }
    public NightTimeWindow NightTimeWindow { get; set; }
    public VehicleTypeMultipliers VehicleTypeMultipliers { get; set; }
}

public class NightTimeWindow
{
    public int StartHour { get; set; }
    public int EndHour { get; set; }
}

public class VehicleTypeMultipliers
{
    public decimal Standard { get; set; }
    public decimal Van { get; set; }
    public decimal Luxury { get; set; }
}
