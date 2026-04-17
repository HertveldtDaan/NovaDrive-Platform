#nullable enable

namespace NovaDrive.Api.Repositories;

public interface IPaymentRepository
{
    Task<Payment?> GetPaymentByRideId(int rideId);
    Task AddPayment(Payment payment);
}

public sealed class PaymentRepository(NovaDriveDbContext _context) : IPaymentRepository
{
    public async Task<Payment?> GetPaymentByRideId(int rideId)
    {
        return await _context.Payments.FirstOrDefaultAsync(payment => payment.RideId == rideId);
    }

    public async Task AddPayment(Payment payment)
    {
        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();
    }
}
